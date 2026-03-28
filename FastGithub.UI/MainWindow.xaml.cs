using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;

namespace FastGithub.UI
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly System.Windows.Forms.NotifyIcon notifyIcon;
        private const string FASTGITHUB_UI = "FastGithub.UI";
        private const string RELEASES_URI = "https://github.com/creazyboyone/FastGithub";

        public MainWindow()
        {
            InitializeComponent();

            var upgrade = new System.Windows.Forms.MenuItem("检测更新(&U)");
            upgrade.Click += (s, e) => Process.Start(RELEASES_URI);

            var startup = new System.Windows.Forms.MenuItem("开机自启动(&S)");
            startup.Checked = IsStartupTaskExists();
            startup.Click += (s, e) => ToggleStartupTask(startup);

            var exit = new System.Windows.Forms.MenuItem("关闭应用(&C)");
            exit.Click += (s, e) => this.Close();

            // 初始化UI设置
            InitializeSettings();

            var version = this.GetType().Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            this.Title = $"{FASTGITHUB_UI} v{version}";
            this.notifyIcon = new System.Windows.Forms.NotifyIcon
            {
                Visible = true,
                Text = FASTGITHUB_UI,
                ContextMenu = new System.Windows.Forms.ContextMenu(new[] { upgrade, startup, exit }),
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath)
            };

            this.notifyIcon.MouseClick += (s, e) =>
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    this.Show();
                    this.Activate();
                    this.WindowState = WindowState.Normal;
                }
            };
        }


        /// <summary>
        /// 拦截最小化事件
        /// </summary>
        /// <param name="e"></param>
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwndSource = (HwndSource)PresentationSource.FromVisual(this);
            hwndSource.AddHook(WndProc);

            IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
            {
                const int WM_SYSCOMMAND = 0x112;
                const int SC_MINIMIZE = 0xf020;
                const int SC_CLOSE = 0xf060;

                if (msg == WM_SYSCOMMAND)
                {
                    if (wParam.ToInt32() == SC_MINIMIZE || wParam.ToInt32() == SC_CLOSE)
                    {
                        this.Hide();
                        handled = true;
                    }
                }
                return IntPtr.Zero;
            }
        }

        /// <summary>
        /// 关闭时
        /// </summary>
        /// <param name="e"></param>
        protected override void OnClosed(EventArgs e)
        {
            this.notifyIcon.Icon = null;
            this.notifyIcon.Dispose();
            base.OnClosed(e);
        }

        /// <summary>
        /// 初始化设置界面
        /// </summary>
        private void InitializeSettings()
        {
            // 初始化开机自启动状态
            chkStartup.IsChecked = IsStartupTaskExists();
            // 初始化静默启动状态
            chkSilentStartup.IsChecked = IsSilentStartupEnabled();
            // 启用/禁用静默启动选项
            chkSilentStartup.IsEnabled = chkStartup.IsChecked == true;
            
            // 添加事件处理
            chkStartup.Checked += (s, e) =>
            {
                ToggleStartupTaskUI(true);
                chkSilentStartup.IsEnabled = true;
            };
            
            chkStartup.Unchecked += (s, e) =>
            {
                ToggleStartupTaskUI(false);
                chkSilentStartup.IsEnabled = false;
            };
            
            chkSilentStartup.Checked += (s, e) =>
            {
                if (chkStartup.IsChecked == true)
                {
                    UpdateStartupTaskWithSilentOption(true);
                }
            };
            
            chkSilentStartup.Unchecked += (s, e) =>
            {
                if (chkStartup.IsChecked == true)
                {
                    UpdateStartupTaskWithSilentOption(false);
                }
            };
        }

        /// <summary>
        /// 检查是否启用了静默启动
        /// </summary>
        /// <returns></returns>
        private bool IsSilentStartupEnabled()
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = "/query /tn FastGithub /fo LIST",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return output.Contains("--silent");
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 切换开机自启动状态（UI触发）
        /// </summary>
        /// <param name="enable"></param>
        private void ToggleStartupTaskUI(bool enable)
        {
            try
            {
                if (enable)
                {
                    // 创建任务
                    var exePath = System.Windows.Forms.Application.ExecutablePath;
                    var arguments = chkSilentStartup.IsChecked == true ? "--silent" : "";
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "schtasks.exe",
                            Arguments = $"/create /tn FastGithub /tr \"{exePath} {arguments}\" /sc ONLOGON /ru {Environment.UserDomainName}\\{Environment.UserName} /rl HIGHEST /f /it",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true
                        }
                    };
                    process.Start();
                    process.WaitForExit();
                }
                else
                {
                    // 删除任务
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "schtasks.exe",
                            Arguments = "/delete /tn FastGithub /f",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true
                        }
                    };
                    process.Start();
                    process.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"操作失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                // 恢复状态
                chkStartup.IsChecked = IsStartupTaskExists();
            }
        }

        /// <summary>
        /// 更新启动任务的静默启动选项
        /// </summary>
        /// <param name="silent"></param>
        private void UpdateStartupTaskWithSilentOption(bool silent)
        {
            try
            {
                // 先删除旧任务
                var deleteProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = "/delete /tn FastGithub /f",
                        Verb = "runas",
                        UseShellExecute = true,
                        CreateNoWindow = true
                    }
                };
                deleteProcess.Start();
                deleteProcess.WaitForExit();
                
                // 创建新任务
                var exePath = System.Windows.Forms.Application.ExecutablePath;
                var arguments = silent ? "--silent" : "";
                var createProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = $"/create /tn FastGithub /tr \"{exePath} {arguments}\" /sc ONLOGON /ru {Environment.UserDomainName}\\{Environment.UserName} /rl HIGHEST /f /it",
                        Verb = "runas",
                        UseShellExecute = true,
                        CreateNoWindow = true
                    }
                };
                createProcess.Start();
                createProcess.WaitForExit();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"操作失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                // 恢复状态
                chkSilentStartup.IsChecked = IsSilentStartupEnabled();
            }
        }

        /// <summary>
        /// 检查开机自启动任务是否存在
        /// </summary>
        /// <returns></returns>
        private bool IsStartupTaskExists()
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "schtasks.exe",
                        Arguments = "/query /tn FastGithub /fo LIST",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return output.Contains("FastGithub");
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 切换开机自启动任务
        /// </summary>
        /// <param name="menuItem"></param>
        private void ToggleStartupTask(System.Windows.Forms.MenuItem menuItem)
        {
            try
            {
                if (menuItem.Checked)
                {
                    // 删除任务
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "schtasks.exe",
                            Arguments = "/delete /tn FastGithub /f",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true
                        }
                    };
                    process.Start();
                    process.WaitForExit();
                    menuItem.Checked = false;
                    // 同步UI状态
                    this.Dispatcher.Invoke(() =>
                    {
                        chkStartup.IsChecked = false;
                        chkSilentStartup.IsEnabled = false;
                    });
                }
                else
                {
                    // 创建任务
                    var exePath = System.Windows.Forms.Application.ExecutablePath;
                    var silent = chkSilentStartup.IsChecked == true;
                    var arguments = silent ? "--silent" : "";
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "schtasks.exe",
                            Arguments = $"/create /tn FastGithub /tr \"{exePath} {arguments}\" /sc ONLOGON /ru {Environment.UserDomainName}\\{Environment.UserName} /rl HIGHEST /f /it",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true
                        }
                    };
                    process.Start();
                    process.WaitForExit();
                    menuItem.Checked = true;
                    // 同步UI状态
                    this.Dispatcher.Invoke(() =>
                    {
                        chkStartup.IsChecked = true;
                        chkSilentStartup.IsEnabled = true;
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"操作失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                // 恢复状态
                menuItem.Checked = IsStartupTaskExists();
                this.Dispatcher.Invoke(() =>
                {
                    chkStartup.IsChecked = IsStartupTaskExists();
                    chkSilentStartup.IsChecked = IsSilentStartupEnabled();
                    chkSilentStartup.IsEnabled = chkStartup.IsChecked == true;
                });
            }
        }
    }
}
