using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using RevitAddIn1.ViewModels;
using RevitAddIn1.Views;

namespace RevitAddIn1.Commands
{
    /// <summary>
    ///     Villa Sheet Manager command - launches MainWindow
    /// </summary>
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            var viewModel = new MainWindowViewModel(UiDocument);
            var view = new MainWindow(viewModel);
            view.ShowDialog();
        }
    }
}