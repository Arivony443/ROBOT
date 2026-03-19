using RoboMate.Model;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System;
using System.Collections.Generic;
using RoboMate.Service;

namespace RoboMate.ViewModel
{
    public class EchiquierViewModel 
    {
        public ObservableCollection<Case> Cases { get; set; }
        private readonly Dictionary<string, BitmapImage> _imageCache = new();

        private string move;

        public string Move
        {
            get { return move; }
            set { move = value; 
            }
        }

        private StockfishService _engine;
        private List<string> _moves = new(); // 🔥 historique des coups


        public EchiquierViewModel()
        {
            Cases = new ObservableCollection<Case>();
            InitialiserEchiquier();
            SetBoard();
            _engine = new StockfishService();
            _engine.DataReceived += OnEngineOutput;
            _engine.Start(@"C:\Users\climi\source\repos\RoboMate\RoboMate\Service\stockfish.exe");

            _engine.Send("uci");
            _engine.Send("isready");
        }

        // Apply a move string like "e2e4" or "a7a5" or numeric "62-44" (ligne/col 1-based) or "52->34"
        public bool ApplyMove(string mv)
        {
            if (string.IsNullOrWhiteSpace(mv)) return false;

            mv = mv.Trim();

            // appliquer le coup joueur
            bool success = false;

            if (mv.Length == 4 && IsFile(mv[0]) && IsRank(mv[1]) && IsFile(mv[2]) && IsRank(mv[3]))
            {
                var from = AlgebraicToCoords(mv.Substring(0, 2));
                var to = AlgebraicToCoords(mv.Substring(2, 2));

                var fromCase = GetCase(from.r, from.c);
                var toCase = GetCase(to.r, to.c);

                if (!ChessRules.IsLegalMove(fromCase, toCase, Cases.ToList()))
                    return false;

                success = MovePiece(from.r, from.c, to.r, to.c);
            }

            if (!success) return false;

            // 🔥 ajouter à l’historique
            _moves.Add(mv);

            // 🔥 envoyer position à Stockfish
            string movesString = string.Join(" ", _moves);

            _engine.Send($"position startpos moves {movesString}");
            _engine.Send("go depth 10"); // ou go movetime 1000

            return true;
        }


        private void OnEngineOutput(string line)
        {
            if (line.StartsWith("bestmove"))
            {
                var move = line.Split(' ')[1];

                App.Current.Dispatcher.Invoke(() =>
                {
                    // 🔥 appliquer le coup IA
                    ApplyEngineMove(move);
                });
            }
        }


        private void ApplyEngineMove(string mv)
        {
            if (mv.Length != 4) return;

            var from = AlgebraicToCoords(mv.Substring(0, 2));
            var to = AlgebraicToCoords(mv.Substring(2, 2));

            MovePiece(from.r, from.c, to.r, to.c);

            // 🔥 ajouter à l’historique aussi
            _moves.Add(mv);
        }

        private static bool IsFile(char c) => c >= 'a' && c <= 'h';
        private static bool IsRank(char c) => c >= '1' && c <= '8';

        private static (int r, int c) AlgebraicToCoords(string alg)
        {
            // alg like e2 -> file e -> col 4; rank 2 -> row 6 (since rank 1 is bottom row (7) if our internal row 0 is top)
            char file = alg[0];
            char rank = alg[1];

            int col = file - 'a';
            int rowFromBottom = rank - '1';
            int row = 7 - rowFromBottom; // convert to 0-based top-origin row
            return (row, col);
        }

        private bool MovePiece(int fromRow, int fromCol, int toRow, int toCol)
        {
            if (!IsOnBoard(fromRow, fromCol) || !IsOnBoard(toRow, toCol)) return false;

            var fromCase = GetCase(fromRow, fromCol);
            var toCase = GetCase(toRow, toCol);

            if (fromCase == null || fromCase.Piece == null) return false;

            // Simple move: move piece reference, overwriting destination
            toCase.Piece = fromCase.Piece;
            fromCase.Piece = null;

            return true;
        }

        private static bool IsOnBoard(int r, int c) => r >= 0 && r < 8 && c >= 0 && c < 8;


        private Case GetCase(int ligne, int colonne)
        {
            return Cases.First(c => c.Ligne == ligne && c.Colonne == colonne);
        }

        private Piece CreatePiece(string nom, string couleur)
        {
            var piece = new Piece
            {
                Nom = nom,
                Couleur = couleur,
                ImageUrl = $"/Images/{nom}{(couleur == "White" ? "B" : "N")}.png"
            };

            // Load and cache the BitmapImage. Use pack URI for resource images.
            try
            {
                var uri = new Uri($"pack://application:,,,/Images/{piece.Nom}{(piece.Couleur == "White" ? "B" : "N")}.png", UriKind.Absolute);

                if (!_imageCache.TryGetValue(uri.ToString(), out var bmp))
                {
                    bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad; // load into memory and release file handles
                    bmp.UriSource = uri;
                    bmp.EndInit();
                    bmp.Freeze(); // make it cross-thread and faster to render
                    _imageCache[uri.ToString()] = bmp;
                }

                piece.Image = bmp;
            }
            catch
            {
                // If image loading fails, leave Image null. UI can handle TargetNullValue.
                piece.Image = null;
            }
            return piece;
        }

        private void SetBoard()
        {
            string[] ordre = { "Tour", "Cavalier", "Fou", "Dame", "Roi", "Fou", "Cavalier", "Tour" };

            for (int j = 0; j < 8; j++)
            {
                GetCase(0, j).Piece = CreatePiece(ordre[j], "Black");
                GetCase(1, j).Piece = CreatePiece("Pion", "Black");

                GetCase(6, j).Piece = CreatePiece("Pion", "White");
                GetCase(7, j).Piece = CreatePiece(ordre[j], "White");
            }
        }



        private void InitialiserEchiquier()
        {
            for (int ligne = 0; ligne < 8; ligne++)
            {
                for (int colonne = 0; colonne < 8; colonne++)
                {
                    Cases.Add(new Case
                    {
                        Ligne = ligne,
                        Colonne = colonne,
                        Couleur = (ligne + colonne) % 2 == 0 ? Brushes.White : Brushes.DarkGray
                    });
                }
            }
        }





    }
}