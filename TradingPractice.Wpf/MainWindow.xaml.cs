using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Collections.ObjectModel;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.ViewModels;
using TradingPractice.Wpf.Integration;

namespace TradingPractice.Wpf
{
    /// <summary>
    /// MainWindow.xaml 的互動邏輯
    /// </summary>
    public partial class MainWindow : Window
    {

        private readonly MainWindowViewModel _viewModel;
      
        public MainWindow()
        {
            InitializeComponent();

            _viewModel = new MainWindowViewModel(
                new MarketReplayLabOfflineTradingEnvironment(),
                new DispatcherUiDispatcher(Dispatcher));
            _viewModel.ReplayCsvPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "Samples", "partial-fill-cancel.csv");
            DataContext = _viewModel;
        }

        protected override void OnClosed(EventArgs e)
        {
            _viewModel.Dispose();
            base.OnClosed(e);
        }





    }
}
