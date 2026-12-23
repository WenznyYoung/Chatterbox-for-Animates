using System.Diagnostics;

namespace Chatterbox;
static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Probe(args.Contains("--connect")));
    }
    internal static void Open(Uri target) => Process.Start(new ProcessStartInfo(target.AbsoluteUri) { UseShellExecute = true });
}

sealed class Probe : Form
{
    readonly ComboBox role = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox token = new() { UseSystemPasswordChar = true, PlaceholderText = "BotFather token · test bot only", MaxLength = 180 };
    readonly Button connect = new() { Text = "Connect", BackColor = Color.PaleTurquoise };
    readonly Button create = new() { Text = "Test creation", BackColor = Color.PeachPuff };
    readonly Button retry = new() { Text = "New username", Enabled = false };
    Telegram? activeTelegram;
    readonly Button stop = new() { Text = "Cancel", Enabled = false };
    readonly TextBox status = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, TabStop = false };
    CancellationTokenSource? running;
    readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Chatterbox.Probe");

    public Probe(bool auto)
    {
        Text = "Chatterbox for Animates · Connection probe";
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(552, 542);
        BackColor = Color.FromArgb(243, 247, 249);
        ForeColor = Color.FromArgb(20, 41, 52);
        void Place(Control c, int x, int y, int w, int h)
        {
            c.SetBounds(x, y, w, h);
            Controls.Add(c);
        }
        void LabelAt(string label, int y, bool bold = false) => Place(new Label
        {
            Text = label,
            Font = bold ? new Font(Font, FontStyle.Bold) : Font,
            AutoEllipsis = true
        }, 22, y, 510, 25);
        LabelAt("1    Animates · Direct MCP", 20, true);
        LabelAt("Sign in through your browser. This only checks the tool list.", 50);
        role.Items.AddRange(Animates.Roles.Keys.ToArray());
        role.SelectedIndex = 0;
        Place(role, 22, 82, 350, 32); Place(connect, 384, 78, 146, 33);
        LabelAt("2    Telegram · Managed Bot", 138, true);
        LabelAt("Select the Companion above. Use a dedicated Manager Bot.", 168);
        Place(token, 22, 201, 350, 32); Place(create, 384, 196, 146, 33);
        LabelAt("Display names can repeat. Each @username must be unique.", 242);
        Place(new Label { Text = "Username taken? Close the form and click", AutoEllipsis = true }, 22, 273, 354, 25);
        Place(retry, 384, 266, 146, 33);
        LabelAt("Connection results", 314, true);
        Place(status, 22, 343, 508, 123);
        Place(new Label { Text = "No tokens or chat messages saved.", AutoSize = true }, 22, 493, 336, 25);
        Place(stop, 414, 486, 116, 33);
        retry.Click += (_, _) =>
        {
            try { activeTelegram?.RetryName?.Invoke(); }
            catch (OperationCanceledException) { }
            catch (System.ComponentModel.Win32Exception) { Log("Telegram · could not open the new link. Try again."); }
        };
        connect.Click += async (_, _) => await Run(true);
        create.Click += async (_, _) => await Run(false);
        stop.Click += (_, _) => { retry.Enabled = false; running?.Cancel(); };
        FormClosing += (_, _) => running?.Cancel();
        Shown += async (_, _) => { if (auto) await Run(true); };
    }

    void Log(string message)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(() => Log(message)); return; }
        status.AppendText(message + Environment.NewLine);
        try
        {
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "checks.txt"), DateTime.UtcNow.ToString("u") + " " + message + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    async Task Run(bool animates)
    {
        if (running != null) return;
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        running = cts;
        connect.Enabled = create.Enabled = role.Enabled = token.Enabled = false;
        stop.Enabled = true;
        try
        {
            if (animates) Log(await Animates.Check(role.Text, Log, cts.Token));
            else
            {
                using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(35) };
                Log("Telegram · checking the manager…");
                activeTelegram = new Telegram(http, role.Text);
                Log(await activeTelegram.Check(token.Text.Trim(), name => MessageBox.Show(this,
                    $"Enable management and listen for bot creation events on @{name}?\n\nUse a dedicated test bot. Telegram will ask before creating a real {role.Text} bot with a random six-character tag. Both bots remain in your account after this test.",
                    "Confirm test manager", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) == DialogResult.OK,
                    Program.Open,
                    message => { retry.Enabled = activeTelegram?.RetryName != null; Log(message); }, cts.Token));
            }
        }
        catch (ProbeError ex) { Log(ex.Message); }
        catch (OperationCanceledException) { Log("Cancelled or timed out."); }
        catch (Exception ex)
        {
            // Network exception messages can contain URLs with credentials.
            var root = ex.GetBaseException();
            string code = root is HttpRequestException error ? error.StatusCode?.ToString() ?? error.HttpRequestError.ToString() : "";
            Log($"Failed · {ex.GetType().Name} / {root.GetType().Name} {code}");
        }
        finally
        {
            retry.Enabled = false;
            activeTelegram = null;
            if (!animates) token.Clear();
            running = null;
            connect.Enabled = create.Enabled = role.Enabled = token.Enabled = true;
            stop.Enabled = false;
        }
    }
}
