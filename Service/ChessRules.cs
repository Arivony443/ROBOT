using RoboMate.Model;
using System.Collections.Generic;
using System.Linq;

namespace RoboMate.Service
{
    public static class ChessRules
    {
        public static bool IsLegalMove(Case from, Case to, IReadOnlyList<Case> board)
        {
            if (from?.Piece == null) return false;
            if (from == to) return false;
            if (to?.Piece != null && to.Piece.Couleur == from.Piece.Couleur) return false;

            switch (from.Piece.Nom)
            {
                case "Pion": return IsLegalPawnMove(from, to, board);
                case "Tour": return IsLegalRookMove(from, to, board);
                case "Fou": return IsLegalBishopMove(from, to, board);
                case "Cavalier": return IsLegalKnightMove(from, to, board);
                case "Dame": return IsLegalQueenMove(from, to, board);
                case "Roi": return IsLegalKingMove(from, to, board);
                default: return false;
            }
        }

        private static Case? GetCase(IReadOnlyList<Case> board, int r, int c)
        {
            return board.FirstOrDefault(x => x.Ligne == r && x.Colonne == c);
        }

        private static bool IsLegalPawnMove(Case from, Case to, IReadOnlyList<Case> board)
        {
            int dir = from.Piece!.Couleur == "White" ? -1 : 1;
            int startRow = from.Piece.Couleur == "White" ? 6 : 1;
            int dr = to.Ligne - from.Ligne;
            int dc = to.Colonne - from.Colonne;

            // forward move
            if (dc == 0)
            {
                // one forward
                if (dr == dir && to.Piece == null) return true;
                // two forward from start
                if (dr == 2 * dir && from.Ligne == startRow)
                {
                    var mid = GetCase(board, from.Ligne + dir, from.Colonne);
                    if (mid != null && mid.Piece == null && to.Piece == null) return true;
                }
                return false;
            }

            // capture
            if (System.Math.Abs(dc) == 1 && dr == dir && to.Piece != null && to.Piece.Couleur != from.Piece.Couleur) return true;

            return false;
        }

        private static bool IsLegalRookMove(Case from, Case to, IReadOnlyList<Case> board)
        {
            if (from.Ligne != to.Ligne && from.Colonne != to.Colonne) return false;
            return IsPathClear(from, to, board);
        }

        private static bool IsLegalBishopMove(Case from, Case to, IReadOnlyList<Case> board)
        {
            int dr = System.Math.Abs(to.Ligne - from.Ligne);
            int dc = System.Math.Abs(to.Colonne - from.Colonne);
            if (dr != dc) return false;
            return IsPathClear(from, to, board);
        }

        private static bool IsLegalQueenMove(Case from, Case to, IReadOnlyList<Case> board)
        {
            int dr = System.Math.Abs(to.Ligne - from.Ligne);
            int dc = System.Math.Abs(to.Colonne - from.Colonne);
            if (dr == dc || from.Ligne == to.Ligne || from.Colonne == to.Colonne)
                return IsPathClear(from, to, board);
            return false;
        }

        private static bool IsLegalKnightMove(Case from, Case to, IReadOnlyList<Case> board)
        {
            int dr = System.Math.Abs(to.Ligne - from.Ligne);
            int dc = System.Math.Abs(to.Colonne - from.Colonne);
            return (dr == 2 && dc == 1) || (dr == 1 && dc == 2);
        }

        private static bool IsLegalKingMove(Case from, Case to, IReadOnlyList<Case> board)
        {
            int dr = System.Math.Abs(to.Ligne - from.Ligne);
            int dc = System.Math.Abs(to.Colonne - from.Colonne);
            if (dr <= 1 && dc <= 1) return true;
            // castling not implemented
            return false;
        }

        private static bool IsPathClear(Case from, Case to, IReadOnlyList<Case> board)
        {
            int dr = to.Ligne - from.Ligne;
            int dc = to.Colonne - from.Colonne;

            int stepR = dr == 0 ? 0 : (dr > 0 ? 1 : -1);
            int stepC = dc == 0 ? 0 : (dc > 0 ? 1 : -1);

            int curR = from.Ligne + stepR;
            int curC = from.Colonne + stepC;

            while (curR != to.Ligne || curC != to.Colonne)
            {
                var c = GetCase(board, curR, curC);
                if (c != null && c.Piece != null) return false;
                curR += stepR;
                curC += stepC;
            }

            return true;
        }
    }
}
