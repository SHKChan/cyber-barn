using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace CyberBarn
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;
        private static string _baseDir;

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Local\\CyberBarnPortableWidgetSingleInstance", out createdNew);
            if (!createdNew)
            {
                return;
            }

            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                WriteCrash("AppDomain", e.ExceptionObject as Exception);
            };

            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                // A bug in one UI handler should never take the whole widget down:
                // log it next to the exe and keep running.
                app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
                {
                    WriteCrash("UI", e.Exception);
                    e.Handled = true;
                };
                MainWindow win = new MainWindow(_baseDir);
                if (ThemeKit.InstallErrors.Count > 0) WriteCrash("ThemeKit", new Exception(string.Join("\n", ThemeKit.InstallErrors.ToArray())));
                win.Show();
                app.Run();
            }
            catch (Exception ex)
            {
                WriteCrash("Startup", ex);
                try
                {
                    MessageBox.Show("赛博牛棚启动失败，详情已写入 crash.log：\n\n" + ex.Message, "赛博牛棚", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch { }
            }
            finally
            {
                if (_singleInstanceMutex != null)
                {
                    try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                    _singleInstanceMutex.Dispose();
                }
            }
        }

        private static void WriteCrash(string where, Exception ex)
        {
            try
            {
                if (ex == null) return;
                string path = Path.Combine(_baseDir ?? AppDomain.CurrentDomain.BaseDirectory, "crash.log");
                FileInfo fi = new FileInfo(path);
                if (fi.Exists && fi.Length > 256 * 1024) File.Delete(path);
                File.AppendAllText(path, string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}: {2}{3}{3}", DateTime.Now, where, ex, Environment.NewLine), Encoding.UTF8);
            }
            catch { }
        }
    }
}
