using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace RoboMate.Model
{
    public class Piece
    {
        public string Nom { get; set; }
        public string Couleur { get; set; }

        // Kept for compatibility; not used by the UI anymore.
        public string ImageUrl { get; set; }

        // Cached ImageSource used by the UI to avoid reloading/decoding images repeatedly.
        public ImageSource? Image { get; set; }


    }
}
