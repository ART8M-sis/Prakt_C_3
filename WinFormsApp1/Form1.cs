using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace WinFormsApp1
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtFolderPath.Text = fbd.SelectedPath;
                }
            }
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            string folder = txtFolderPath.Text.Trim();
            if (!Directory.Exists(folder))
            {
                MessageBox.Show("Папки не існує.", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            btnBrowse.Enabled = false;
            btnStart.Enabled = false;
            progressBar.Value = 0;
            rtbLog.Clear();
            lblTime.Text = "Час: --";

            try
            {
                await Task.Run(() => ProcessFiles(folder));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Критична помилка: {ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnBrowse.Enabled = true;
                btnStart.Enabled = true;
            }
        }

        private void ProcessFiles(string folder)
        {
            string[] files = Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories);
            int totalFiles = files.Length;

            this.Invoke((Action)(() =>
            {
                progressBar.Maximum = totalFiles;
                LogMessage($"Знайдено {totalFiles} файлів.");
            }));

            if (totalFiles == 0)
            {
                this.Invoke((Action)(() => LogMessage("Немає файлів для обробки.")));
                return;
            }

            var sw = Stopwatch.StartNew();
            using (var countdown = new CountdownEvent(totalFiles))
            {
                foreach (string file in files)
                {
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try
                        {
                            string fileName = Path.GetFileName(file);
                            this.Invoke((Action)(() => LogMessage($"Почато шифрування: {fileName}")));

                            string text = File.ReadAllText(file, Encoding.UTF8);
                            string encrypted = new string(text.Select(c => (char)(c ^ 42)).ToArray());
                            File.WriteAllText(file, encrypted, Encoding.UTF8);

                            this.Invoke((Action)(() => progressBar.Value++));
                        }
                        catch (Exception ex)
                        {
                            this.Invoke((Action)(() => LogMessage($"Помилка у файлі {Path.GetFileName(file)}: {ex.Message}")));
                        }
                        finally
                        {
                            countdown.Signal();
                        }
                    });
                }

                countdown.Wait();
            }

            sw.Stop();

            this.Invoke((Action)(() =>
            {
                LogMessage($"\nОброблено {totalFiles} файлів за {sw.ElapsedMilliseconds} мс");
                lblTime.Text = $"Час: {sw.ElapsedMilliseconds} мс";
            }));
        }

        private void LogMessage(string message)
        {
            rtbLog.AppendText(message + Environment.NewLine);
            rtbLog.ScrollToCaret();
        }
    }
}