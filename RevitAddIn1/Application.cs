using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RevitAddIn1.Commands;
using System;
using System.IO;
using System.Reflection;
using System.Windows;

namespace RevitAddIn1
{
    /// <summary>
    ///     Application entry point
    /// </summary>
    [UsedImplicitly]
    public class Application : ExternalApplication
    {
        public override void OnStartup()
        {
            string baseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

            string[] assembliesToLoad =
            {
                "MaterialDesignThemes.Wpf.dll",
                "MaterialDesignColors.dll",
                "Microsoft.Xaml.Behaviors.dll",
                "ControlzEx.dll"
            };

            foreach (string dll in assembliesToLoad)
            {
                string dllPath = Path.Combine(baseDir, dll);

                if (File.Exists(dllPath))
                {
                    try
                    {
                        Assembly.LoadFrom(dllPath);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Failed to load {dll}: {ex.Message}");
                    }
                }
                else
                {
                    MessageBox.Show($"Missing DLL: {dllPath}");
                }
            }
            CreateRibbon();
        }

        private void CreateRibbon()
        {
            var panel = Application.CreatePanel("Villa Tools", "NAGA BIM");

            panel.AddPushButton<StartupCommand>("Villa Sheet\nManager")
                .SetImage("/RevitAddIn1;component/Resources/Icons/Key166.png")
                .SetLargeImage("/RevitAddIn1;component/Resources/Icons/Key322.png")
                .SetToolTip("Automatically crop villa views and place them on corresponding sheets");
        }
    }
}