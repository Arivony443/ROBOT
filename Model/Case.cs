using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Windows.Media;

namespace RoboMate.Model
{
    public class Case : INotifyPropertyChanged
    {
        public int Ligne { get; set; }
        public int Colonne { get; set; }

        public Brush Couleur { get; set; }

        private Piece? _piece;
        public Piece? Piece
        {
            get => _piece;
            set
            {
                if (_piece != value)
                {
                    _piece = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Piece)));
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

    }
}
