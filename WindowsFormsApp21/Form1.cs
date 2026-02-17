using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Diagnostics;

namespace ProgramBlockerClient
{
    public class ClientForm : Form
    {
        private List<string> blockedPrograms = new List<string>();
        private TcpClient client;
        private Thread receiveThread;
        private Thread monitorThread;
        private bool isConnected = false;
        private bool isMonitoring = false;
        private string configFilePath = "blocked_programs_client.txt";

        // Элементы управления
        private Label lblStatus;
        private ListBox listBoxBlocked;
        private TextBox txtLogs;
        private Button btnConnect;
        private Button btnDisconnect;
        private Button btnRequestSettings;
        private TextBox txtServerIP;
        private TextBox txtServerPort;
        private Label lblLastUpdate;

        public ClientForm()
        {
            SetupForm();
            LoadBlockedPrograms();
            StartMonitoring();
        }

        private void SetupForm()
        {
            this.Text = "Program Blocker - Клиент";
            this.Size = new Size(650, 550);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormClosing += ClientForm_FormClosing;

            // TabControl
            TabControl tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;

            TabPage tabConnection = new TabPage("Подключение");
            TabPage tabPrograms = new TabPage("Заблокированные программы");
            TabPage tabLogs = new TabPage("Логи");

            tabControl.TabPages.Add(tabConnection);
            tabControl.TabPages.Add(tabPrograms);
            tabControl.TabPages.Add(tabLogs);

            InitializeConnectionTab(tabConnection);
            InitializeProgramsTab(tabPrograms);
            InitializeLogsTab(tabLogs);

            this.Controls.Add(tabControl);
        }

        private void InitializeConnectionTab(TabPage tabPage)
        {
            tabPage.BackColor = Color.White;

            GroupBox gbConnection = new GroupBox();
            gbConnection.Text = "Подключение к серверу";
            gbConnection.Size = new Size(600, 200);
            gbConnection.Location = new Point(10, 10);

            Label lblServerIP = new Label();
            lblServerIP.Text = "IP адрес сервера:";
            lblServerIP.Location = new Point(20, 30);
            lblServerIP.Size = new Size(120, 25);

            txtServerIP = new TextBox();
            txtServerIP.Name = "txtServerIP";
            txtServerIP.Text = "127.0.0.1";
            txtServerIP.Location = new Point(150, 30);
            txtServerIP.Size = new Size(150, 25);

            Label lblPort = new Label();
            lblPort.Text = "Порт:";
            lblPort.Location = new Point(310, 30);
            lblPort.Size = new Size(40, 25);

            txtServerPort = new TextBox();
            txtServerPort.Name = "txtServerPort";
            txtServerPort.Text = "8888";
            txtServerPort.Location = new Point(360, 30);
            txtServerPort.Size = new Size(60, 25);

            btnConnect = new Button();
            btnConnect.Name = "btnConnect";
            btnConnect.Text = "Подключиться";
            btnConnect.Location = new Point(20, 70);
            btnConnect.Size = new Size(150, 35);
            btnConnect.Click += BtnConnect_Click;

            btnDisconnect = new Button();
            btnDisconnect.Name = "btnDisconnect";
            btnDisconnect.Text = "Отключиться";
            btnDisconnect.Location = new Point(180, 70);
            btnDisconnect.Size = new Size(150, 35);
            btnDisconnect.Click += BtnDisconnect_Click;
            btnDisconnect.Enabled = false;

            btnRequestSettings = new Button();
            btnRequestSettings.Name = "btnRequestSettings";
            btnRequestSettings.Text = "Запросить настройки";
            btnRequestSettings.Location = new Point(340, 70);
            btnRequestSettings.Size = new Size(150, 35);
            btnRequestSettings.Click += BtnRequestSettings_Click;
            btnRequestSettings.Enabled = false;

            lblStatus = new Label();
            lblStatus.Name = "lblStatus";
            lblStatus.Text = "Статус: Не подключено";
            lblStatus.Location = new Point(20, 120);
            lblStatus.Size = new Size(300, 25);
            lblStatus.Font = new Font("Arial", 10, FontStyle.Bold);
            lblStatus.ForeColor = Color.Red;

            lblLastUpdate = new Label();
            lblLastUpdate.Name = "lblLastUpdate";
            lblLastUpdate.Text = "Последнее обновление: никогда";
            lblLastUpdate.Location = new Point(20, 150);
            lblLastUpdate.Size = new Size(300, 25);

            gbConnection.Controls.Add(lblServerIP);
            gbConnection.Controls.Add(txtServerIP);
            gbConnection.Controls.Add(lblPort);
            gbConnection.Controls.Add(txtServerPort);
            gbConnection.Controls.Add(btnConnect);
            gbConnection.Controls.Add(btnDisconnect);
            gbConnection.Controls.Add(btnRequestSettings);
            gbConnection.Controls.Add(lblStatus);
            gbConnection.Controls.Add(lblLastUpdate);
            tabPage.Controls.Add(gbConnection);

        }

        private void InitializeProgramsTab(TabPage tabPage)
        {
            tabPage.BackColor = Color.White;

            Label lblTitle = new Label();
            lblTitle.Text = "Список заблокированных программ (получен с сервера):";
            lblTitle.Location = new Point(10, 10);
            lblTitle.Size = new Size(400, 25);
            lblTitle.Font = new Font("Arial", 10, FontStyle.Bold);

            listBoxBlocked = new ListBox();
            listBoxBlocked.Name = "listBoxBlocked";
            listBoxBlocked.Location = new Point(10, 40);
            listBoxBlocked.Size = new Size(600, 350);
            listBoxBlocked.Font = new Font("Consolas", 9);
            listBoxBlocked.HorizontalScrollbar = true;

            UpdateBlockedListBox();

            tabPage.Controls.Add(lblTitle);
            tabPage.Controls.Add(listBoxBlocked);
        }

        private void InitializeLogsTab(TabPage tabPage)
        {
            tabPage.BackColor = Color.White;

            txtLogs = new TextBox();
            txtLogs.Name = "txtLogs";
            txtLogs.Multiline = true;
            txtLogs.Dock = DockStyle.Fill;
            txtLogs.Font = new Font("Consolas", 9);
            txtLogs.ScrollBars = ScrollBars.Both;
            txtLogs.ReadOnly = true;
            txtLogs.BackColor = Color.Black;
            txtLogs.ForeColor = Color.Lime;

            tabPage.Controls.Add(txtLogs);
        }

        #region Обработчики событий

        private void BtnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                string ip = txtServerIP.Text;
                if (string.IsNullOrWhiteSpace(ip))
                {
                    ShowError("Введите IP адрес сервера!");
                    return;
                }

                if (!int.TryParse(txtServerPort.Text, out int port))
                {
                    ShowError("Неверный номер порта!");
                    return;
                }

                AddLog($"Попытка подключения к {ip}:{port}...");

                client = new TcpClient();

                IAsyncResult result = client.BeginConnect(ip, port, null, null);
                bool success = result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(5));

                if (!success)
                {
                    client.Close();
                    ShowError("Таймаут подключения. Сервер не отвечает.");
                    return;
                }

                client.EndConnect(result);

                isConnected = true;

                btnConnect.Enabled = false;
                btnDisconnect.Enabled = true;
                btnRequestSettings.Enabled = true;

                lblStatus.Text = "Статус: Подключено";
                lblStatus.ForeColor = Color.Green;

                AddLog($"Успешно подключено к серверу {ip}:{port}");
                receiveThread = new Thread(ReceiveData);
                receiveThread.IsBackground = true;
                receiveThread.Start();
                RequestSettings();
            }
            catch (SocketException ex)
            {
                string errorMessage;

                if (ex.SocketErrorCode == SocketError.ConnectionRefused)
                {
                    errorMessage = "Соединение отклонено. Сервер не запущен или блокируется брандмауэром.";
                }
                else if (ex.SocketErrorCode == SocketError.TimedOut)
                {
                    errorMessage = "Таймаут подключения. Сервер не отвечает.";
                }
                else if (ex.SocketErrorCode == SocketError.HostNotFound)
                {
                    errorMessage = "Хост не найден. Проверьте IP адрес.";
                }
                else if (ex.SocketErrorCode == SocketError.HostUnreachable)
                {
                    errorMessage = "Хост недоступен.";
                }
                else
                {
                    errorMessage = $"Ошибка подключения: {ex.Message}";
                }

                ShowError(errorMessage);

                client?.Close();
                client = null;
                isConnected = false;

                btnConnect.Enabled = true;
                btnDisconnect.Enabled = false;
                btnRequestSettings.Enabled = false;

                lblStatus.Text = "Статус: Не подключено";
                lblStatus.ForeColor = Color.Red;
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");

                client?.Close();
                client = null;
                isConnected = false;

                btnConnect.Enabled = true;
                btnDisconnect.Enabled = false;
                btnRequestSettings.Enabled = false;

                lblStatus.Text = "Статус: Не подключено";
                lblStatus.ForeColor = Color.Red;
            }
        }

        private void BtnDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                isConnected = false;

                if (client != null && client.Connected)
                {
                    client.Close();
                }

                AddLog("Отключено от сервера");
            }
            catch (Exception ex)
            {
                AddLog($"Ошибка при отключении: {ex.Message}");
            }
            finally
            {
                btnConnect.Enabled = true;
                btnDisconnect.Enabled = false;
                btnRequestSettings.Enabled = false;

                lblStatus.Text = "Статус: Не подключено";
                lblStatus.ForeColor = Color.Red;
            }
        }

        private void BtnRequestSettings_Click(object sender, EventArgs e)
        {
            if (isConnected && client != null && client.Connected)
            {
                RequestSettings();
            }
            else
            {
                ShowError("Нет подключения к серверу!");
            }
        }

        private void ClientForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            isConnected = false;
            isMonitoring = false;

            client?.Close();

            Thread.Sleep(100);
        }

        private void RequestSettings()
        {
            if (client == null || !client.Connected)
            {
                ShowError("Нет подключения к серверу!");
                return;
            }

            try
            {
                NetworkStream stream = client.GetStream();
                if (stream == null) return;

                string request = "REQUEST_SETTINGS";
                byte[] data = Encoding.UTF8.GetBytes(request);
                stream.Write(data, 0, data.Length);

                AddLog("Запрос настроек отправлен серверу");
            }
            catch (Exception ex)
            {
                AddLog($"Ошибка при запросе настроек: {ex.Message}");
            }
        }

        private void ReceiveData()
        {
            try
            {
                NetworkStream stream = client.GetStream();
                byte[] buffer = new byte[4096];

                while (isConnected && client != null && client.Connected)
                {
                    if (stream.DataAvailable)
                    {
                        int bytesRead = stream.Read(buffer, 0, buffer.Length);
                        if (bytesRead > 0)
                        {
                            string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                            ProcessServerMessage(message);
                        }
                    }
                    Thread.Sleep(100);
                }
            }
            catch (Exception ex)
            {
                if (isConnected)
                {
                    Invoke((MethodInvoker)delegate
                    {
                        AddLog($"Ошибка приема данных: {ex.Message}");
                        BtnDisconnect_Click(null, null);
                    });
                }
            }
        }

        private void ProcessServerMessage(string message)
        {
            Invoke((MethodInvoker)delegate
            {
                AddLog($"Получено от сервера: {message}");

                if (message.StartsWith("SETTINGS|"))
                {
                 
                    string settingsData = message.Substring(9);
                    string[] programs = settingsData.Split('|');

                    blockedPrograms.Clear();
                    foreach (var program in programs)
                    {
                        if (!string.IsNullOrEmpty(program))
                        {
                            blockedPrograms.Add(program);
                        }
                    }

                    SaveBlockedPrograms();
                    UpdateBlockedListBox();
                    UpdateLastUpdateTime();

                    AddLog($"Получено {blockedPrograms.Count} заблокированных программ");
                }
                else if (message.StartsWith("MESSAGE|"))
                {
                
                    string text = message.Substring(8);
                    MessageBox.Show($"Сообщение от сервера:\n{text}", "Информация",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            });
        }

        private void StartMonitoring()
        {
            isMonitoring = true;
            monitorThread = new Thread(MonitorPrograms);
            monitorThread.IsBackground = true;
            monitorThread.Start();
        }

        private void MonitorPrograms()
        {
            while (isMonitoring)
            {
                try
                {
                    var processes = Process.GetProcesses();
                    foreach (var process in processes)
                    {
                        if (!string.IsNullOrEmpty(process.ProcessName))
                        {
                            string processName = process.ProcessName + ".exe";

                            // Проверка без LINQ для C# 7.3
                            bool isBlocked = false;
                            foreach (var blocked in blockedPrograms)
                            {
                                if (string.Equals(processName, blocked, StringComparison.OrdinalIgnoreCase))
                                {
                                    isBlocked = true;
                                    break;
                                }
                            }

                            if (isBlocked)
                            {
                                try
                                {
                                    process.Kill();
                                    Invoke((MethodInvoker)delegate
                                    {
                                        AddLog($"Заблокирован процесс: {process.ProcessName} (PID: {process.Id})");
                                    });
                                }
                                catch (Exception ex)
                                {
                                    Invoke((MethodInvoker)delegate
                                    {
                                        AddLog($"Не удалось заблокировать {process.ProcessName}: {ex.Message}");
                                    });
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Invoke((MethodInvoker)delegate
                    {
                        AddLog($"Ошибка мониторинга: {ex.Message}");
                    });
                }

                Thread.Sleep(3000); // Проверка каждые 3 секунды
            }
        }

        #endregion

        #region Вспомогательные методы

        private void LoadBlockedPrograms()
        {
            try
            {
                if (File.Exists(configFilePath))
                {
                    blockedPrograms = new List<string>();
                    string[] lines = File.ReadAllLines(configFilePath);
                    foreach (string line in lines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            blockedPrograms.Add(line);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AddLog($"Ошибка загрузки настроек: {ex.Message}");
            }
        }

        private void SaveBlockedPrograms()
        {
            try
            {
                File.WriteAllLines(configFilePath, blockedPrograms);
            }
            catch (Exception ex)
            {
                AddLog($"Ошибка сохранения настроек: {ex.Message}");
            }
        }

        private void UpdateBlockedListBox()
        {
            if (listBoxBlocked != null)
            {
                listBoxBlocked.Items.Clear();
                foreach (var program in blockedPrograms)
                {
                    listBoxBlocked.Items.Add(program);
                }
            }
        }

        private void UpdateLastUpdateTime()
        {
            if (lblLastUpdate != null)
            {
                lblLastUpdate.Text = $"Последнее обновление: {DateTime.Now:HH:mm:ss}";
            }
        }

        private void AddLog(string message)
        {
            if (txtLogs != null && !txtLogs.IsDisposed)
            {
                if (txtLogs.InvokeRequired)
                {
                    txtLogs.Invoke(new Action<string>(AddLog), message);
                }
                else
                {
                    txtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\r\n");
                    txtLogs.ScrollToCaret();
                }
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            AddLog($"ОШИБКА: {message}");
        }

    }
    #endregion
}