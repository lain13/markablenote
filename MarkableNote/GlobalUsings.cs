// Resolve WPF vs WinForms type ambiguities when UseWindowsForms is enabled.
// WinForms is only used for FolderBrowserDialog interop.
global using Application = System.Windows.Application;
global using MessageBox = System.Windows.MessageBox;
global using UserControl = System.Windows.Controls.UserControl;
global using KeyEventArgs = System.Windows.Input.KeyEventArgs;
