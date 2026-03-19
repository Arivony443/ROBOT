using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace RoboMate
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Set the DataContext so bindings in XAML can find the ViewModel
            DataContext = new ViewModel.EchiquierViewModel();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModel.EchiquierViewModel vm)
            {
                var moved = vm.ApplyMove(vm.Move);
                if (!moved)
                {
                    MessageBox.Show("Coup invalide ou introuvable.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                input.Clear();
                input.Focus();
            }
        }
    }
}