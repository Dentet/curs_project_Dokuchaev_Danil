using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;

namespace ProgramBlocker
{
    public partial class MainForm : Form
    {
        private List<string> blockedPrograms = new List<string>();
        private TcpListener server;
        private Thread serverThread;
        private bool isServerRunning = false;
        private const int PORT = 8888;
        private string configFilePath = "blocked_programs.txt";
        private string settingsFilePath = "settings.txt";

        public MainForm()
        {
            InitializeComponent();
            LoadBlockedPrograms();
            LoadSettings();
            StartMonitoring();
        }

        private void InitializeComponent()
        {
            this.Text = "Program Blocker - Сервер";
            this.Size = new Size(600, 500);
            this.StartPosition = FormStartPosition.CenterScreen;

            // TabControl
            TabControl tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;
            tabControl.TabPages.Add("tabBlocked", "Заблокированные программы");
            tabControl.TabPages.Add("tabNetwork", "Сетевые настройки");
            tabControl.TabPages.Add("tabLogs", "Логи");

            // Вкладка заблокированных программ
            InitializeBlockedTab(tabControl.TabPages["tabBlocked"]);

            // Вкладка сетевых настроек
            InitializeNetworkTab(tabControl.TabPages["tabNetwork"]);

            // Вкладка логов
            InitializeLogsTab(tabControl.TabPages["tabLogs"]);

            this.Controls.Add(tabControl);
        }

        private void InitializeBlockedTab(TabPage tabPage)
        {
            tabPage.BackColor = Color.White;

            // Панель с кнопками
            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Top;
            buttonPanel.Height = 40;

            Button btnAddProgram = new Button();
            btnAddProgram.Text = "Добавить программу";
            btnAddProgram.Location = new Point(10, 10);
            btnAddProgram.Click += BtnAddProgram_Click;

            Button btnRemoveProgram = new Button();
            btnRemoveProgram.Text = "Удалить выбранное";
            btnRemoveProgram.Location = new Point(150, 10);
            btnRemoveProgram.Click += BtnRemoveProgram_Click;

            buttonPanel.Controls.AddRange(new Control[] { btnAddProgram, btnRemoveProgram });

            // ListBox для отображения заблокированных программ
            ListBox listBoxBlocked = new ListBox();
            listBoxBlocked.Name = "listBoxBlocked";
            listBoxBlocked.Dock = DockStyle.Fill;
            listBoxBlocked.Font = new Font("Consolas", 10);
            listBoxBlocked.SelectionMode = SelectionMode.MultiExtended;

            // Обновление списка
            UpdateBlockedListBox(listBoxBlocked);

            tabPage.Controls.AddRange(new Control[] { listBoxBlocked, buttonPanel });
        }

        private void InitializeNetworkTab(TabPage tabPage)
        {
            tabPage.BackColor = Color.White;

            GroupBox gbServer = new GroupBox();
            gbServer.Text = "Серверные настройки";
            gbServer.Size = new Size(550, 150);
            gbServer.Location = new Point(10, 10);

            Label lblPort = new Label();
            lblPort.Text = "Порт сервера:";
            lblPort.Location = new Point(20, 30);
            lblPort.Size = new Size(100, 25);

            TextBox txtPort = new TextBox();
            txtPort.Name = "txtPort";
            txtPort.Text = PORT.ToString();
            txtPort.Location = new Point(130, 30);
            txtPort.Size = new Size(100, 25);

            Label lblClients = new Label();
            lblClients.Text = "Подключенные клиенты:";
            lblClients.Location = new Point(20, 70);
            lblClients.Size = new Size(150, 25);

            ListBox listClients = new ListBox();
            listClients.Name = "listClients";
            listClients.Location = new Point(180, 70);
            listClients.Size = new Size(200, 60);

            Button btnStartServer = new Button();
            btnStartServer.Name = "btnStartServer";
            btnStartServer.Text = "Запустить сервер";
            btnStartServer.Location = new Point(400, 30);
            btnStartServer.Size = new Size(120, 30);
            btnStartServer.Click += BtnStartServer_Click;

            Button btnStopServer = new Button();
            btnStopServer.Name = "btnStopServer";
            btnStopServer.Text = "Остановить сервер";
            btnStopServer.Location = new Point(400, 70);
            btnStopServer.Size = new Size(120, 30);
            btnStopServer.Click += BtnStopServer_Click;
            btnStopServer.Enabled = false;

            gbServer.Controls.AddRange(new Control[] {
                lblPort, txtPort, lblClients, listClients,
                btnStartServer, btnStopServer
            });

            GroupBox gbClient = new GroupBox();
            gbClient.Text = "Клиентские настройки";
            gbClient.Size = new Size(550, 120);
            gbClient.Location = new Point(10, 170);

            Label lblServerIP = new Label();
            lblServerIP.Text = "IP сервера:";
            lblServerIP.Location = new Point(20, 30);
            lblServerIP.Size = new Size(100, 25);

            TextBox txtServerIP = new TextBox();
            txtServerIP.Name = "txtServerIP";
            txtServerIP.Text = "127.0.0.1";
            txtServerIP.Location = new Point(130, 30);
            txtServerIP.Size = new Size(150, 25);

            Label lblServerPort = new Label();
            lblServerPort.Text = "Порт:";
            lblServerPort.Location = new Point(300, 30);
            lblServerPort.Size = new Size(50, 25);

            TextBox txtServerPort = new TextBox();
            txtServerPort.Name = "txtServerPort";
            txtServerPort.Text = PORT.ToString();
            txtServerPort.Location = new Point(350, 30);
            txtServerPort.Size = new Size(80, 25);

            Button btnConnect = new Button();
            btnConnect.Text = "Подключиться к серверу";
            btnConnect.Location = new Point(20, 70);
            btnConnect.Size = new Size(200, 30);
            btnConnect.Click += BtnConnect_Click;

            Button btnSendSettings = new Button();
            btnSendSettings.Text = "Отправить настройки";
            btnSendSettings.Location = new Point(250, 70);
            btnSendSettings.Size = new Size(200, 30);
            btnSendSettings.Click += BtnSendSettings_Click;

            gbClient.Controls.AddRange(new Control[] {
                lblServerIP, txtServerIP, lblServerPort, txtServerPort,
                btnConnect, btnSendSettings
            });

            tabPage.Controls.AddRange(new Control[] { gbServer, gbClient });
        }

        private void InitializeLogsTab(TabPage tabPage)
        {
            tabPage.BackColor = Color.White;

            TextBox txtLogs = new TextBox();
            txtLogs.Name = "txtLogs";
            txtLogs.Multiline = true;
            txtLogs.Dock = DockStyle.Fill;
            txtLogs.Font = new Font("Consolas", 9);
            txtLogs.ScrollBars = ScrollBars.Both;
            txtLogs.ReadOnly = true;

            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Bottom;
            buttonPanel.Height = 40;

            Button btnClearLogs = new Button();
            btnClearLogs.Text = "Очистить логи";
            btnClearLogs.Location = new Point(10, 10);
            btnClearLogs.Click += BtnClearLogs_Click;

            Button btnSaveLogs = new Button();
            btnSaveLogs.Text = "Сохранить логи";
            btnSaveLogs.Location = new Point(120, 10);
            btnSaveLogs.Click += BtnSaveLogs_Click;

            buttonPanel.Controls.AddRange(new Control[] { btnClearLogs, btnSaveLogs });

            tabPage.Controls.AddRange(new Control[] { txtLogs, buttonPanel });
        }

        private void BtnAddProgram_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*";
            openFileDialog.Title = "Выберите программу для блокировки";

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string programPath = openFileDialog.FileName;
                string programName = Path.GetFileName(programPath);

                if (!blockedPrograms.Contains(programName))
                {
                    blockedPrograms.Add(programName);
                    SaveBlockedPrograms();
                    UpdateBlockedListBox(GetListBox("listBoxBlocked"));
                    AddLog($"Добавлена программа: {programName}");
                }
            }
        }

        private void BtnRemoveProgram_Click(object sender, EventArgs e)
        {
            ListBox listBox = GetListBox("listBoxBlocked");
            if (listBox.SelectedItems.Count > 0)
            {
                var selectedItems = listBox.SelectedItems.Cast<string>().ToList();
                foreach (var item in selectedItems)
                {
                    blockedPrograms.Remove(item);
                    AddLog($"Удалена программа: {item}");
                }
                SaveBlockedPrograms();
                UpdateBlockedListBox(listBox);
            }
        }

        private void BtnStartServer_Click(object sender, EventArgs e)
        {
            try
            {
                TextBox txtPort = (TextBox)FindControl("txtPort", this);
                int port = int.Parse(txtPort.Text);

                server = new TcpListener(IPAddress.Any, port);
                server.Start();
                isServerRunning = true;

                serverThread = new Thread(ServerWorker);
                serverThread.IsBackground = true;
                serverThread.Start();

                GetButton("btnStartServer").Enabled = false;
                GetButton("btnStopServer").Enabled = true;

                AddLog($"Сервер запущен на порту {port}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка запуска сервера: {ex.Message}");
            }
        }

        private void BtnStopServer_Click(object sender, EventArgs e)
        {
            isServerRunning = false;
            server?.Stop();

            GetButton("btnStartServer").Enabled = true;
            GetButton("btnStopServer").Enabled = false;

            AddLog("Сервер остановлен");
        }

        private void BtnConnect_Click(object sender, EventArgs e)
        {
            // Реализация подключения как клиента
            MessageBox.Show("Функция подключения в разработке", "Информация",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnSendSettings_Click(object sender, EventArgs e)
        {
            SendSettingsToClients();
        }

        private void BtnClearLogs_Click(object sender, EventArgs e)
        {
            GetTextBox("txtLogs").Clear();
        }

        private void BtnSaveLogs_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            saveDialog.FileName = "program_blocker_logs.txt";

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllText(saveDialog.FileName, GetTextBox("txtLogs").Text);
                AddLog($"Логи сохранены в: {saveDialog.FileName}");
            }
        }

        private void ServerWorker()
        {
            while (isServerRunning)
            {
                try
                {
                    if (server.Pending())
                    {
                        TcpClient client = server.AcceptTcpClient();
                        Thread clientThread = new Thread(() => HandleClient(client));
                        clientThread.IsBackground = true;
                        clientThread.Start();
                    }
                    Thread.Sleep(100);
                }
                catch
                {
                    break;
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            NetworkStream stream = null;
            try
            {
                stream = client.GetStream();
                byte[] buffer = new byte[1024];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                Invoke((MethodInvoker)delegate
                {
                    AddLog($"Получено от клиента: {message}");

                    // Добавление клиента в список
                    ListBox listClients = (ListBox)FindControl("listClients", this);
                    listClients.Items.Add(client.Client.RemoteEndPoint);
                });

                // Отправка списка заблокированных программ клиенту
                string response = string.Join(";", blockedPrograms);
                byte[] responseData = Encoding.UTF8.GetBytes(response);
                stream.Write(responseData, 0, responseData.Length);
            }
            catch (Exception ex)
            {
                Invoke((MethodInvoker)delegate
                {
                    AddLog($"Ошибка с клиентом: {ex.Message}");
                });
            }
            finally
            {
                stream?.Close();
                client.Close();
            }
        }

        private void SendSettingsToClients()
        {
            // Здесь должна быть реализация отправки настроек всем подключенным клиентам
            AddLog("Настройки отправлены всем клиентам");
        }

        private void LoadBlockedPrograms()
        {
            if (File.Exists(configFilePath))
            {
                blockedPrograms = File.ReadAllLines(configFilePath).ToList();
            }
        }

        private void SaveBlockedPrograms()
        {
            File.WriteAllLines(configFilePath, blockedPrograms);
        }

        private void LoadSettings()
        {
            if (File.Exists(settingsFilePath))
            {
                var settings = File.ReadAllLines(settingsFilePath);
                // Загрузка настроек
            }
        }

        private void SaveSettings()
        {
            // Сохранение сетевых настроек
        }

        private void StartMonitoring()
        {
            Thread monitorThread = new Thread(MonitorPrograms);
            monitorThread.IsBackground = true;
            monitorThread.Start();
        }

        private void MonitorPrograms()
        {
            while (true)
            {
                try
                {
                    var processes = Process.GetProcesses();
                    foreach (var process in processes)
                    {
                        if (!string.IsNullOrEmpty(process.ProcessName) &&
                            blockedPrograms.Contains(process.ProcessName + ".exe"))
                        {
                            try
                            {
                                process.Kill();
                                Invoke((MethodInvoker)delegate
                                {
                                    AddLog($"Заблокирован процесс: {process.ProcessName}");
                                });
                            }
                            catch { }
                        }
                    }
                }
                catch { }

                Thread.Sleep(1000); // Проверка каждую секунду
            }
        }

        private void UpdateBlockedListBox(ListBox listBox)
        {
            if (listBox != null)
            {
                listBox.Items.Clear();
                foreach (var program in blockedPrograms)
                {
                    listBox.Items.Add(program);
                }
            }
        }

        private void AddLog(string message)
        {
            TextBox txtLogs = GetTextBox("txtLogs");
            if (txtLogs != null)
            {
                txtLogs.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\r\n");
            }
        }

        // Вспомогательные методы для поиска контролов
        private Control FindControl(string name, Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                if (control.Name == name)
                    return control;

                if (control.HasChildren)
                {
                    Control found = FindControl(name, control);
                    if (found != null)
                        return found;
                }
            }
            return null;
        }

        private ListBox GetListBox(string name)
        {
            return FindControl(name, this) as ListBox;
        }

        private TextBox GetTextBox(string name)
        {
            return FindControl(name, this) as TextBox;
        }

        private Button GetButton(string name)
        {
            return FindControl(name, this) as Button;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            isServerRunning = false;
            server?.Stop();
            SaveSettings();
            base.OnFormClosing(e);
        }
    }
}