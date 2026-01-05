using System;
using System.Windows.Forms;
using BroadbandDataLinkHMI;

namespace BroadbandDataLinkHMI
{
    internal static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            // 设置应用程序异常处理
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"应用程序启动失败: {ex.Message}", "错误", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            HandleException(e.Exception);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                HandleException(ex);
            }
        }

        private static void HandleException(Exception ex)
        {
            string errorMessage = $"发生未处理的异常:\n\n{ex.Message}\n\n{ex.StackTrace}";
            
            MessageBox.Show(errorMessage, "应用程序错误", 
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            
            // 记录错误日志
            try
            {
                string logPath = System.IO.Path.Combine(
                    Application.StartupPath, 
                    $"error_{DateTime.Now:yyyyMMdd_HHmmss}.log"
                );
                
                System.IO.File.WriteAllText(logPath, errorMessage);
            }
            catch
            {
                // 忽略日志写入错误
            }
        }
    }
}