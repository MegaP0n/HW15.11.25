using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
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
using System.Windows.Threading;

namespace HW15._11._25
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _timer;
        private bool _isMonitoring;
        private ObservableCollection<ProcessInfo> _processes;
        private ProcessInfo[] _allProcesses;
        private ProcessInfo _selectedProcess;

        public MainWindow()
        {
            InitializeComponent();
            _processes = new ObservableCollection<ProcessInfo>();
            ProcessesListBox.ItemsSource = _processes;

            _timer = new DispatcherTimer();
            _timer.Tick += Timer_Tick;
        }

        private void ControlButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isMonitoring)
            {
                _timer.Stop();
                _isMonitoring = false;
                ControlButton.Content = "Запустить мониторинг";
                StatusText.Text = "Мониторинг остановлен";
            }
            else
            {
                int interval = (int)IntervalSlider.Value;
                _timer.Interval = TimeSpan.FromSeconds(interval);
                _timer.Start();
                _isMonitoring = true;
                ControlButton.Content = "Остановить мониторинг";
                StatusText.Text = "Мониторинг запущен";

                UpdateProcesses();
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            UpdateProcesses();
        }

        private void UpdateProcesses()
        {
            try
            {
                _allProcesses = Process.GetProcesses()
                    .Where(p => !string.IsNullOrEmpty(p.ProcessName))
                    .Select(p =>
                    {
                        try
                        {
                            return new ProcessInfo
                            {
                                Name = p.ProcessName,
                                Id = p.Id,
                                MemoryMB = p.WorkingSet64 / 1024.0 / 1024.0,
                                Threads = p.Threads.Count,
                                ProcessObject = p
                            };
                        }
                        catch
                        {
                            return new ProcessInfo
                            {
                                Name = p.ProcessName,
                                Id = p.Id,
                                MemoryMB = p.WorkingSet64 / 1024.0 / 1024.0,
                                Threads = 0,
                                ProcessObject = p
                            };
                        }
                    })
                    .OrderBy(p => p.Name)
                    .ToArray();

                Dispatcher.Invoke(() =>
                {
                    var selectedProcess = ProcessesListBox.SelectedItem as ProcessInfo;

                    _processes.Clear();
                    foreach (var process in _allProcesses)
                    {
                        _processes.Add(process);
                    }

                    if (selectedProcess != null)
                    {
                        var currentProcess = _processes.FirstOrDefault(p => p.Id == selectedProcess.Id);
                        if (currentProcess != null)
                        {
                            ProcessesListBox.SelectedItem = currentProcess;
                        }
                    }

                    ProcessCountText.Text = $"Процессов: {_processes.Count}";
                    StatusText.Text = $"Обновлено: {DateTime.Now:HH:mm:ss}";
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    StatusText.Text = $"Ошибка: {ex.Message}";
                });
            }
        }

        private void ProcessesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedProcess = ProcessesListBox.SelectedItem as ProcessInfo;

            if (_selectedProcess != null)
            {
                ShowProcessDetails(_selectedProcess);
            }
            else
            {
                HideProcessDetails();
            }
        }

        private void ShowProcessDetails(ProcessInfo process)
        {
            try
            {
                using (var detailedProcess = Process.GetProcessById(process.Id))
                {
                    int instances = _allProcesses?.Count(p => p.Name == process.Name) ?? 1;

                    DetailName.Text = detailedProcess.ProcessName;
                    DetailId.Text = detailedProcess.Id.ToString();
                    DetailThreads.Text = detailedProcess.Threads.Count.ToString();
                    DetailInstances.Text = instances.ToString();
                    DetailMemory.Text = $"{process.MemoryMB:F1} МБ";

                    try
                    {
                        DetailStartTime.Text = detailedProcess.StartTime.ToString("dd.MM.yyyy HH:mm:ss");
                    }
                    catch
                    {
                        DetailStartTime.Text = "Недоступно";
                    }

                    try
                    {
                        var cpuTime = detailedProcess.TotalProcessorTime;
                        DetailCpuTime.Text = $"{cpuTime.Hours:00}:{cpuTime.Minutes:00}:{cpuTime.Seconds:00}";
                    }
                    catch
                    {
                        DetailCpuTime.Text = "Недоступно";
                    }

                    bool isSystemProcess = IsSystemProcess(detailedProcess);
                    DetailStatus.Text = isSystemProcess ? "Системный процесс" : "Пользовательский процесс";
                    DetailStatus.Foreground = isSystemProcess ? System.Windows.Media.Brushes.Red : System.Windows.Media.Brushes.Green;

                    KillProcessButton.IsEnabled = !isSystemProcess;

                    DetailPanel.Visibility = Visibility.Visible;
                    NoSelectionText.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                DetailName.Text = process.Name;
                DetailId.Text = process.Id.ToString();
                DetailThreads.Text = process.Threads.ToString();
                DetailInstances.Text = "Недоступно";
                DetailMemory.Text = $"{process.MemoryMB:F1} МБ";
                DetailStartTime.Text = "Недоступно";
                DetailCpuTime.Text = "Недоступно";
                DetailStatus.Text = "Недоступно";
                DetailStatus.Foreground = System.Windows.Media.Brushes.Gray;

                KillProcessButton.IsEnabled = false;

                DetailPanel.Visibility = Visibility.Visible;
                NoSelectionText.Visibility = Visibility.Collapsed;
            }
        }

        private bool IsSystemProcess(Process process)
        {
            try
            {
                string processName = process.ProcessName.ToLower();
                int processId = process.Id;

                string[] systemProcesses = {
                    "system", "svchost", "services", "lsass", "winlogon", "csrss",
                    "smss", "wininit", "taskhost", "dwm", "explorer", "runtimebroker"
                };

                return systemProcesses.Contains(processName) || processId < 1000;
            }
            catch
            {
                return false;
            }
        }

        private void HideProcessDetails()
        {
            DetailPanel.Visibility = Visibility.Collapsed;
            NoSelectionText.Visibility = Visibility.Visible;
        }

        private void KillProcessButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProcess != null)
            {
                KillProcess(_selectedProcess, false);
            }
        }

        private void KillProcess(ProcessInfo process, bool killTree)
        {
            try
            {
                string processName = process.Name;
                int processId = process.Id;

                string message = killTree
                    ? $"Вы уверены, что хотите завершить процесс '{processName}' (ID: {processId}) и все его дочерние процессы?"
                    : $"Вы уверены, что хотите завершить процесс '{processName}' (ID: {processId})?";

                var result = MessageBox.Show(message, "Подтверждение завершения процесса",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    using (var proc = Process.GetProcessById(processId))
                    {
                        if (killTree)
                        {
                            KillChildProcesses(processId);
                        }

                        proc.Kill();
                        proc.WaitForExit(5000);

                        StatusText.Text = $"Процесс '{processName}' успешно завершен";

                        UpdateProcesses();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось завершить процесс: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void KillChildProcesses(int parentProcessId)
        {
            try
            {
                // Получаем все процессы и ищем дочерние
                var allProcesses = Process.GetProcesses();
                foreach (var process in allProcesses)
                {
                    try
                    {
                        // Проверяем, является ли процесс дочерним (упрощенная проверка)
                        if (process.Id != parentProcessId &&
                            process.ProcessName.Contains("chrome") || // Пример для браузера
                            process.ProcessName.Contains("node") ||   // Пример для Node.js
                            process.ProcessName.Contains("python"))   // Пример для Python
                        {
                            // В реальном приложении здесь была бы более сложная логика
                            // определения родительско-дочерних отношений
                            process.Kill();
                        }
                    }
                    catch
                    {
                        // Игнорируем процессы, которые не можем завершить
                    }
                }
            }
            catch
            {
                // Игнорируем ошибки при завершении дочерних процессов
            }
        }
    }

    public class ProcessInfo
    {
        public string Name { get; set; }
        public int Id { get; set; }
        public double MemoryMB { get; set; }
        public int Threads { get; set; }
        public Process ProcessObject { get; set; }
    }

}