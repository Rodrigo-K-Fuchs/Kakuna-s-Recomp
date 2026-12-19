// Kakuna's Recomp launcher 3.7: Kakuna Mix 3.7 (Clancy 1.10.0 base, recommended) and Kakuna Mix 2.3.1
// (LarpCity base, the earlier one), the Kerosene mod menu on or off, and updates from GitHub Releases.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Kakuna's Recomp Launcher")]
[assembly: System.Reflection.AssemblyVersion("3.7.0.0")]

namespace Kakuna
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // `--jogar`: starts the game with the saved settings at once (for a desktop shortcut).
            // `--atualizado`: started by the update script after it copied a new version in.
            // `--atualizar`: looks for a new version and installs it without asking (as the button does).
            Application.Run(new LauncherForm(Array.IndexOf(args, "--jogar") >= 0, Array.IndexOf(args, "--atualizar") >= 0));
        }
    }

    class LauncherForm : Form
    {
        const string Repo = "Rodrigo-K-Fuchs/Kakuna-s-Recomp";
        const string Asset = "KakunaRecomp.zip";
        // The settings file's layout: 3 from launcher 3.7 on. An older launcher.ini (2.x) had the LarpCity
        // build's cache in cache_dir; it is read as the 2.3.1 cache and Kakuna Mix 3.7 is chosen.
        const string Format = "3";
        // The mod menu: Kerosene (bin\mods\Kerosene.asi) and ViceHook (bin\mods\ViceHook.dll), the plugin host it
        // runs in. Both recompilers load every .asi and .dll in bin\mods and skip a file named .off, so the launcher
        // turns them on or off by their names: no setting reaches the game, its pipeline cache stays as it is.
        static readonly string[] ModFiles = { "ViceHook.dll", "Kerosene.asi" };

        static readonly string[] Keys = { "mix37", "mix231" };

        readonly string home = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        readonly string iniPath;
        readonly Dictionary<string, string> ini = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        TextBox gameDir, gameExe, dataDir, cacheDir;
        ComboBox recomp, console, graphics, streaming;
        Label streamLabel, mixHead, oldHead, hint;
        CheckBox modMenu, writeLog, dred, cardTimes;
        CheckBox reserve, buffers, textures, mips, sparse, triggers37, fsr37, barriers;
        CheckBox lodCut, lightTriggers, fsr31;
        readonly string[] caches = new string[2];
        int shown;
        Label status, versionLabel;
        Button play, update, compare;
        Process running;
        volatile bool busy;
        readonly bool unattended;

        public LauncherForm(bool autoPlay, bool updateNow)
        {
            unattended = updateNow;
            iniPath = Path.Combine(home, "launcher.ini");
            LoadIni();
            bool old = Get("format", "") != Format;

            Text = "Kakuna's Recomp";
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(700, Math.Min(890, Screen.PrimaryScreen.WorkingArea.Height - 58));
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 3, AutoScroll = true };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            Controls.Add(layout);

            AddFull(layout, Head("Recompilador", 0));
            recomp = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };
            recomp.Items.AddRange(new object[] { "Kakuna Mix 3.7 (base Clancy 1.10.0, recomendado)", "Kakuna Mix 2.3.1 (anterior, base LarpCity)" });
            AddRow(layout, "Qual usar", recomp);

            AddFull(layout, Head("Arquivos do jogo", 14));
            gameDir = PathRow(layout, "Pasta do jogo", Get("game_dir", ""), true, "Escolha a pasta com os arquivos do jogo");
            gameExe = PathRow(layout, "Executável do jogo", Get("game_exe", ""), false, "Escolha o executável do jogo (.exe)");
            // One saves folder for both: the progress and the F10 settings carry over between them. From a 2.x
            // launcher.ini, the saves of the build last played there (Kakuna Mix's, or Clancy seco's).
            string saves = Get("data_dir", Path.Combine(LocalApp(), "saves"));
            if (old && Get("recomp", "") == "clancy") saves = Get("data_dir_clancy", saves);
            dataDir = PathRow(layout, "Pasta dos saves", saves, true, "Pasta dos saves (a mesma nas duas versões)");
            // One cache each: their shader translators differ.
            caches[0] = old ? Path.Combine(LocalApp(), "cache-mix") : Get("cache_dir", Path.Combine(LocalApp(), "cache-mix"));
            caches[1] = old ? Get("cache_dir", Path.Combine(LocalApp(), "cache-larp")) : Get("cache_dir_231", Path.Combine(LocalApp(), "cache-larp"));
            cacheDir = PathRow(layout, "Pasta do cache", "", true, "Cache de shaders da versão escolhida (uma pasta para cada versão)");

            AddFull(layout, Head("Configurações", 14));
            console = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
            console.Items.AddRange(new object[] { "Series S (recomendado, placas de 8 GB)", "Series X (placas de 12 GB ou mais)" });
            console.SelectedIndex = Get("console", "series-s") == "series-x" ? 1 : 0;
            AddRow(layout, "Perfil do console", console);

            graphics = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };
            graphics.Items.AddRange(new object[] { "Desempenho (mais fps; texturas e sombras um nível abaixo)", "Manual (fica o que você escolher no F10)" });
            graphics.SelectedIndex = Get("graphics", "desempenho") == "manual" ? 1 : 0;
            AddRow(layout, "Perfil gráfico", graphics);

            streaming = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420 };
            streaming.Items.AddRange(new object[] { "A do jogo (cerca de 4 GB na Series S)", "3 GB (meio-termo)", "Automática (pode faltar conteúdo em placas de 8 GB)", "2,5 GB só nas categorias (preserva o limite total)" });
            string sb = Get("stream", "cat2500");
            streaming.SelectedIndex = sb == "cat2500" ? 3 : sb == "auto" ? 2 : sb == "3000" ? 1 : 0;
            streamLabel = AddRow(layout, "Memória de streaming", streaming);

            modMenu = Check(layout, "Mod menu Kerosene (F4 no jogo, ou RB + Esquerda no controle)", Get("mod_menu", "0") == "1");
            writeLog = Check(layout, "Gravar log (pasta logs, para enviar em caso de problema)", Get("log", "1") == "1");
            dred = Check(layout, "Diagnóstico de travamento da placa (DRED; custa um pouco de fps)", Get("dred", "0") == "1");
            cardTimes = Check(layout, "Medir no log o tempo da placa por etapa (para análise de fps)", Get("card_times", "0") == "1");

            mixHead = Head("Ajustes da Mix 3.7", 12);
            AddFull(layout, mixHead);
            reserve = Check(layout, "Reservar a memória de vídeo do jogo com o Windows (placas de até 10 GB)", Get("reserve", "1") == "1");
            buffers = Check(layout, "Blocos menores para buffers em placas de até 8 GB", Get("buffers37", "1") == "1");
            textures = Check(layout, "Texturas em blocos de até 16 MiB", Get("textures37", "1") == "1");
            mips = Check(layout, "Preservar texturas pequenas ao liberar espaço do cache", Get("mips37", "1") == "1");
            sparse = Check(layout, "Evitar consultas repetidas a blocos de memória ociosos", Get("sparse37", "1") == "1");
            triggers37 = Check(layout, "Gatilhos leves (contam como apertados até o fim a 60% do curso)", Get("triggers37", "0") == "1");
            fsr37 = Check(layout, "FSR 3.1 em vez do FSR 4 (com a escala escolhida no F10)", Get("fsr37", "0") == "1");
            barriers = Check(layout, "Agrupar barreiras de GPU compatíveis (experimental)", Get("barriers37", "0") == "1");

            oldHead = Head("Ajustes da 2.3.1", 12);
            AddFull(layout, oldHead);
            lodCut = Check(layout, "Corte de LOD (mais fps; objetos distantes com menos detalhe)", Get("lod_cut", "1") == "1");
            lightTriggers = Check(layout, "Gatilhos leves (contam como apertados até o fim a 60% do curso)", Get("light_triggers", "1") == "1");
            fsr31 = Check(layout, "FSR 3.1 em vez do FSR 4 (mais leve nas placas RX 5000, 6000 e 7000)", Get("fsr31", "1") == "1");

            hint = new Label { MaximumSize = new Size(470, 0), AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(0, 8, 0, 0) };
            AddRow(layout, "", hint);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(12, 5, 12, 9), BackColor = SystemColors.ControlLight };
            play = new Button { Text = "Jogar", Width = 130, Height = 38, Font = new Font(Font.FontFamily, 11f, FontStyle.Bold) };
            update = new Button { Text = "Atualizar", Width = 130, Height = 38 };
            compare = new Button { Text = "Comparar partidas", Width = 160, Height = 38 };
            play.Click += delegate { Launch(); };
            update.Click += delegate { RunUpdate(); };
            compare.Click += delegate { Bench.Show(this, Path.Combine(home, "logs")); };
            buttons.Controls.Add(play); buttons.Controls.Add(update); buttons.Controls.Add(compare);
            Controls.Add(buttons);

            versionLabel = new Label { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(0, 10, 0, 0) };
            AddFull(layout, versionLabel);
            status = new Label { AutoSize = false, Dock = DockStyle.Fill, Height = 60, ForeColor = SystemColors.GrayText };
            AddFull(layout, status);

            int pick = old ? 0 : Array.IndexOf(Keys, Get("recomp", Keys[0]));
            shown = recomp.SelectedIndex = pick < 0 ? 0 : pick;
            cacheDir.Text = caches[shown];
            ShowVersion(null);
            ShowRecomp();
            recomp.SelectedIndexChanged += delegate { ShowRecomp(); };
            gameDir.TextChanged += delegate { GuessExe(); };
            FormClosing += delegate { SaveIni(); };
            if (autoPlay) Shown += delegate { Launch(); };
            else if (updateNow) Shown += delegate { RunUpdate(); };
            else Shown += delegate { CheckInBackground(); };
        }

        static string LocalApp() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KakunaRecomp"); }
        bool Mix() { return recomp.SelectedIndex == 0; }
        string RecompilerName() { return Mix() ? @"bin\mix\clancy.exe" : @"bin\larp.exe"; }
        string Recompiler() { return Path.Combine(home, RecompilerName()); }
        string BuildLabel() { return Mix() ? "Kakuna Mix 3.7 (Clancy 1.10.0)" : "Kakuna Mix 2.3.1"; }
        string ModDir() { return Path.Combine(home, "bin", "mods"); }

        // Shows the chosen build's cache folder (keeping what was typed for the other) and its own settings.
        void ShowRecomp()
        {
            caches[shown] = cacheDir.Text.Trim();
            shown = recomp.SelectedIndex;
            cacheDir.Text = caches[shown];
            Control panel = graphics.Parent;
            panel.SuspendLayout();
            try
            {
                mixHead.Visible = Mix();
                foreach (var c in new[] { reserve, buffers, textures, mips, sparse, triggers37, fsr37, barriers }) c.Visible = Mix();
                oldHead.Visible = streamLabel.Visible = streaming.Visible = !Mix();
                foreach (var c in new[] { lodCut, lightTriggers, fsr31 }) c.Visible = !Mix();
                hint.Text = Mix()
                    ? "A 3.7 é o Clancy 1.10.0 com os ajustes do Kakuna. No jogo: F10 abre o menu do recompilador (FSR, teclado e mouse, gráficos) e F9 mostra o fps."
                    : "A 2.3.1 é a versão anterior, na base LarpCity. Fica como reserva caso a 3.7 não rode bem no seu PC.";
            }
            finally { panel.ResumeLayout(true); }
            if (!busy && (running == null || running.HasExited))
                SetStatus(File.Exists(Recompiler()) ? "Pronto: " + BuildLabel() + "." : "Não achei " + RecompilerName() + ". Clique em Atualizar para baixar a versão completa.");
        }

        string VersionFile() { return Path.Combine(home, "version.txt"); }

        string Installed()
        {
            try { return File.Exists(VersionFile()) ? File.ReadAllText(VersionFile()).Trim() : ""; } catch { return ""; }
        }

        void ShowVersion(string latest)
        {
            string have = Installed();
            string text = "Versão instalada: " + (have.Length > 0 ? have : "nenhuma");
            if (latest != null) text += latest == have ? "  (a mais recente)" : Newer(latest) ? "   |   Nova no GitHub: " + latest : "  (mais nova que a do GitHub, " + latest + ")";
            versionLabel.Text = text;
        }

        void SetStatus(string s) { status.Text = s; }

        // Whether a Release tag (vX.Y.Z) is newer than the installed version (a test build, vX.Y.Z-..., counts
        // as older than vX.Y.Z); a tag that does not read as a version counts as newer when it differs.
        bool Newer(string tag)
        {
            Version a, b;
            string have = Installed();
            if (Version.TryParse(tag.TrimStart('v', 'V'), out a) && Version.TryParse(have.TrimStart('v', 'V').Split('-')[0], out b))
                return a > b || (a == b && have.Contains("-"));
            return tag != have;
        }

        string Get(string key, string fallback) { string v; return ini.TryGetValue(key, out v) && v.Length > 0 ? v : fallback; }

        void LoadIni()
        {
            if (!File.Exists(iniPath)) return;
            foreach (var line in File.ReadAllLines(iniPath, Encoding.UTF8))
            {
                int eq = line.IndexOf('=');
                if (eq > 0 && !line.StartsWith("#")) ini[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
        }

        void SaveIni()
        {
            caches[shown] = cacheDir.Text.Trim();
            var lines = new List<string> {
                "# Kakuna's Recomp launcher",
                "format=" + Format,
                "game_dir=" + gameDir.Text.Trim(), "game_exe=" + gameExe.Text.Trim(),
                "recomp=" + Keys[recomp.SelectedIndex],
                "data_dir=" + dataDir.Text.Trim(), "cache_dir=" + caches[0], "cache_dir_231=" + caches[1],
                "console=" + (console.SelectedIndex == 1 ? "series-x" : "series-s"),
                "graphics=" + (graphics.SelectedIndex == 1 ? "manual" : "desempenho"),
                "mod_menu=" + B(modMenu), "log=" + B(writeLog), "dred=" + B(dred), "card_times=" + B(cardTimes),
                "reserve=" + B(reserve), "buffers37=" + B(buffers), "textures37=" + B(textures), "mips37=" + B(mips),
                "sparse37=" + B(sparse), "triggers37=" + B(triggers37), "fsr37=" + B(fsr37), "barriers37=" + B(barriers),
                "stream=" + (streaming.SelectedIndex == 3 ? "cat2500" : streaming.SelectedIndex == 2 ? "auto" : streaming.SelectedIndex == 1 ? "3000" : "jogo"),
                "lod_cut=" + B(lodCut), "light_triggers=" + B(lightTriggers), "fsr31=" + B(fsr31)
            };
            try { File.WriteAllLines(iniPath, lines.ToArray(), Encoding.UTF8); } catch { }
        }

        static string B(CheckBox c) { return c.Checked ? "1" : "0"; }

        Label Head(string text, int top)
        {
            return new Label { Text = text, Font = new Font(Font, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, top, 0, 6) };
        }

        TextBox PathRow(TableLayoutPanel t, string label, string value, bool folder, string hint)
        {
            var box = new TextBox { Text = value, Dock = DockStyle.Fill, Margin = new Padding(0, 3, 6, 3) };
            var pick = new Button { Text = "Procurar...", Dock = DockStyle.Fill, Height = 27 };
            pick.Click += delegate
            {
                if (folder)
                {
                    using (var d = new FolderBrowserDialog { Description = hint, SelectedPath = box.Text, ShowNewFolderButton = true })
                        if (d.ShowDialog(this) == DialogResult.OK) box.Text = d.SelectedPath;
                }
                else
                {
                    using (var d = new OpenFileDialog { Title = hint, Filter = "Executável (*.exe)|*.exe", InitialDirectory = Directory.Exists(gameDir.Text) ? gameDir.Text : "" })
                        if (d.ShowDialog(this) == DialogResult.OK) box.Text = d.FileName;
                }
            };
            int row = t.RowCount++;
            t.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 7, 6, 0) }, 0, row);
            t.Controls.Add(box, 1, row);
            t.Controls.Add(pick, 2, row);
            return box;
        }

        Label AddRow(TableLayoutPanel t, string label, Control c)
        {
            int row = t.RowCount++;
            var name = new Label { Text = label, AutoSize = true, Margin = new Padding(0, 7, 6, 0) };
            t.Controls.Add(name, 0, row);
            t.Controls.Add(c, 1, row);
            t.SetColumnSpan(c, 2);
            return name;
        }

        void AddFull(TableLayoutPanel t, Control c)
        {
            int row = t.RowCount++;
            t.Controls.Add(c, 0, row);
            t.SetColumnSpan(c, 3);
        }

        CheckBox Check(TableLayoutPanel t, string text, bool on)
        {
            var c = new CheckBox { Text = text, Checked = on, AutoSize = true, Margin = new Padding(0, 3, 0, 3) };
            int row = t.RowCount++;
            t.Controls.Add(c, 1, row);
            t.SetColumnSpan(c, 2);
            return c;
        }

        void GuessExe()
        {
            if (gameExe.Text.Trim().Length > 0 && File.Exists(gameExe.Text.Trim())) return;
            try
            {
                if (!Directory.Exists(gameDir.Text)) return;
                var exes = Directory.GetFiles(gameDir.Text, "*.exe", SearchOption.TopDirectoryOnly);
                if (exes.Length == 1) gameExe.Text = exes[0];
            }
            catch { }
        }

        // What the chosen build gets, as environment variables.
        Dictionary<string, string> Settings()
        {
            var e = new Dictionary<string, string>();
            string cache = cacheDir.Text.Trim();
            if (Mix())
            {
                string dir = Path.GetDirectoryName(Recompiler());
                e["CLANCY_GAME_DIR"] = gameDir.Text.Trim();
                e["CLANCY_DATA_DIR"] = dataDir.Text.Trim();
                e["CLANCY_CACHE_DIR"] = cache;
                e["CLANCY_SHADER_REPLACE"] = Path.Combine(dir, "shader-replace");
                // The FidelityFX DLLs are the 2.3.1's, byte for byte: one copy in bin\fsr.
                e["CLANCY_FSR_PATH"] = Path.Combine(home, "bin", "fsr");
                // Clancy's own, for cards of 8 GB or less: buffers in 32 MiB blocks and empty blocks given back sooner.
                if (buffers.Checked) e["CLANCY_SMALL_HEAPS"] = "1";
                if (textures.Checked) e["CLANCY_TEXHEAP_MB"] = "16";
                // Kakuna's (crates/clancy-gpu mips.rs and sparse.rs, clancy-hle gameinput.rs).
                if (mips.Checked) e["CLANCY_KAKUNA_MIPS"] = "1";
                if (sparse.Checked) e["CLANCY_KAKUNA_SPARSE"] = "1";
                if (triggers37.Checked) e["CLANCY_KAKUNA_TRIGGERS"] = "1";
                if (barriers.Checked) e["CLANCY_BARRIER_BATCH"] = "1";
                if (fsr37.Checked) e["CLANCY_FSR_VERSION"] = "3.1";
                // On by default in Clancy below 10 GB: asks Windows to keep the process' card memory resident.
                if (!reserve.Checked) e["CLANCY_VRAM_RESERVE"] = "0";
                if (dred.Checked) e["CLANCY_D3D12_DRED"] = "1";
                if (cardTimes.Checked && writeLog.Checked) e["CLANCY_CARD_TIMES"] = "1";
                return e;
            }
            // Kakuna Mix 2.3.1, as its launcher ran it. Clancy's two fixes for the card stopping as the world
            // first loads (ported to it, off by default there).
            e["LARP_ALIAS_INIT"] = "1"; e["LARP_SKIP_UNBUILT_RT"] = "1";
            if (lodCut.Checked)
            {
                e["LARP_LOD_SCALE"] = "0.35"; e["LARP_SMALL_CULL"] = "2.5"; e["LARP_VEHICLE_LOD_BIAS"] = "0.5";
            }
            if (lightTriggers.Checked) e["LARP_TRIGGER_FULL"] = "0.6";
            if (dred.Checked) e["LARP_D3D12_DRED"] = "1";
            if (fsr31.Checked) e["LARP_FSR_VERSION"] = "3.1";
            if (cardTimes.Checked && writeLog.Checked) e["LARP_CARD_TIMES"] = "1";
            if (graphics.SelectedIndex == 0) e["LARP_KEPT_MIPS_MB"] = "128";
            if (streaming.SelectedIndex == 3) e["LARP_STREAM_CATEGORIES_ONLY"] = "1";
            e["LARP_GAME_DIR"] = gameDir.Text.Trim();
            e["LARP_DATA_DIR"] = dataDir.Text.Trim();
            e["LARP_CACHE_DIR"] = cache;
            return e;
        }

        // The 2.3.1's stream pool budget (--stream-budget, MB): 2500 with LARP_STREAM_CATEGORIES_ONLY lowers the
        // title's category budgets alone; 4000 is not below the title's own (3977 MB as a Series S).
        string StreamBudget()
        {
            if (Mix()) return null;
            switch (streaming.SelectedIndex)
            {
                case 0: return "4000";
                case 1: return "3000";
                case 3: return "2500";
                default: return null;
            }
        }

        // The Desempenho profile (RX 6650 XT 8 GB, December 2026): written into the game's settings.ini in the
        // saves folder (the file F10 writes too) before each start, for both builds; Kakuna Mix 3.7 was measured
        // with it. Texture detail one level down and the effects that cost the most for what they show.
        static readonly string[][] Profile = {
            new[] { "picture", "texture_detail", "1 level down" },
            new[] { "picture", "vignette", "off" },
            new[] { "picture", "film_grain", "off" },
            new[] { "picture", "lens_flares", "off" },
            new[] { "untested", "directional_shadow_quality", "low" },
            new[] { "untested", "shadow_soft_shadows", "medium" },
            new[] { "untested", "shadow_particle_shadows", "off" },
            new[] { "untested", "decal_quality", "medium" },
            new[] { "untested", "deepsurface_quality", "medium" },
            new[] { "untested", "mirror_quality", "medium" },
            new[] { "untested", "people_texture_limit", "high" },
            new[] { "untested", "people_props_texture_limit", "high" },
            new[] { "untested", "volumetrics_quality", "low" },
            new[] { "untested", "volumetrics_lighting_quality", "low" },
            new[] { "untested", "water_quality", "low" },
            new[] { "untested", "water_lighting_quality", "low" },
            new[] { "untested", "water_reflection_res_x", "256" },
            new[] { "untested", "water_reflection_res_y", "128" },
            new[] { "untested", "water_reflection_ssr", "off" },
            new[] { "untested", "water_simulation_quality", "low" },
            new[] { "untested", "water_surface_wave_sim_quality", "low" },
            new[] { "untested", "water_tessellation_quality", "low" },
            new[] { "untested", "bvh_quality", "low" },
            new[] { "untested", "rt_directional_shadows", "low" },
            new[] { "untested", "rt_local_shadows", "low" },
        };

        // Only the profile's keys change; the rest of the file, its comments, line ends and byte order mark stay.
        static int ApplyProfile(string data)
        {
            string title = Path.Combine(data, "7952987A");
            Directory.CreateDirectory(title);
            string path = Path.Combine(title, "settings.ini");
            byte[] raw = File.Exists(path) ? File.ReadAllBytes(path) : new byte[0];
            bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
            string text = new UTF8Encoding(false).GetString(raw, bom ? 3 : 0, raw.Length - (bom ? 3 : 0));
            string nl = text.Length == 0 || text.Contains("\r\n") ? "\r\n" : "\n";
            var lines = new List<string>(text.Replace("\r\n", "\n").Split('\n'));
            if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
            foreach (var p in Profile) SetKey(lines, p[0], p[1], p[2]);
            string written = string.Join(nl, lines.ToArray()) + nl;
            if (written == text) return 0;
            File.WriteAllText(path, written, new UTF8Encoding(bom));
            return 1;
        }

        static void SetKey(List<string> lines, string section, string key, string value)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                string t = lines[i].Trim();
                if (t.Length == 0 || t[0] == ';' || t[0] == '#' || t[0] == '[') continue;
                int eq = t.IndexOf('=');
                if (eq <= 0 || !string.Equals(t.Substring(0, eq).Trim(), key, StringComparison.OrdinalIgnoreCase)) continue;
                string rest = t.Substring(eq + 1);
                int sc = rest.IndexOf(';');
                lines[i] = key + " = " + value + (sc >= 0 ? " " + rest.Substring(sc) : "");
                return;
            }
            int head = lines.FindIndex(l => string.Equals(l.Trim(), "[" + section + "]", StringComparison.OrdinalIgnoreCase));
            if (head < 0)
            {
                if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0) lines.Add("");
                lines.Add("[" + section + "]");
                lines.Add(key + " = " + value);
                return;
            }
            int end = lines.FindIndex(head + 1, l => l.Trim().StartsWith("["));
            if (end < 0) end = lines.Count;
            while (end > head + 1 && lines[end - 1].Trim().Length == 0) end--;
            lines.Insert(end, key + " = " + value);
        }

        // Turns the mod menu on (ViceHook.dll and Kerosene.asi) or off (ViceHook.dll.off and Kerosene.asi.off). An
        // update brings the .off files; turning it on takes those newest copies over older ones, turning it off drops
        // the older ones.
        static string SetModMenu(string dir, bool on)
        {
            foreach (var name in ModFiles)
            {
                string file = Path.Combine(dir, name), off = file + ".off";
                if (on)
                {
                    if (!File.Exists(off)) continue;
                    if (File.Exists(file)) File.Delete(file);
                    File.Move(off, file);
                }
                else if (File.Exists(file))
                {
                    if (File.Exists(off)) File.Delete(file);
                    else File.Move(file, off);
                }
            }
            if (!on) return "mod menu: desligado";
            foreach (var name in ModFiles)
                if (!File.Exists(Path.Combine(dir, name))) return "mod menu: não achei bin\\mods\\" + name + "; o jogo abre sem ele";
            return "mod menu: Kerosene ligado (bin\\mods)";
        }

        bool Ready()
        {
            string dir = gameDir.Text.Trim(), exe = gameExe.Text.Trim(), data = dataDir.Text.Trim(), cache = cacheDir.Text.Trim();
            string bin = Path.GetDirectoryName(Recompiler());
            if (!File.Exists(Recompiler())) return Fail("Não achei o recompilador em " + RecompilerName() + ". Clique em Atualizar para baixá-lo.");
            if (!File.Exists(Path.Combine(bin, "D3D12", "D3D12Core.dll"))) return Fail("Falta o D3D12Core.dll ao lado de " + RecompilerName() + ". Clique em Atualizar para baixar a versão completa.");
            if (!Directory.Exists(Path.Combine(bin, "shader-replace"))) return Fail("Falta a pasta shader-replace ao lado de " + RecompilerName() + ". Clique em Atualizar para baixar a versão completa.");
            if (Mix() && !File.Exists(Path.Combine(home, "bin", "fsr", "amd_fidelityfx_loader_dx12.dll"))) return Fail("Falta a pasta bin\\fsr. Clique em Atualizar para baixar a versão completa.");
            if (!Directory.Exists(dir)) return Fail("Escolha a pasta do jogo.");
            if (!File.Exists(exe)) return Fail("Escolha o executável do jogo.");
            if (data.Length == 0 || cache.Length == 0) return Fail("Escolha as pastas dos saves e do cache.");
            string exeDir = Path.GetDirectoryName(Path.GetFullPath(exe));
            if (Inside(data, dir) || Inside(cache, dir) || Inside(data, exeDir) || Inside(cache, exeDir))
                return Fail("Os saves e o cache não podem ficar dentro da pasta do jogo: o launcher não escreve nada nela.");
            if (!File.Exists(Path.Combine(Environment.SystemDirectory, "vcruntime140_1.dll")))
                return Fail("Falta o Visual C++ Redistributable (x64) da Microsoft. Instale-o pelo site da Microsoft e tente de novo.");
            if (GameOpen()) return Fail("O jogo já está aberto.");
            return true;
        }

        static bool GameOpen() { return Process.GetProcessesByName("clancy").Length > 0 || Process.GetProcessesByName("larp").Length > 0; }

        static bool Inside(string path, string folder)
        {
            try
            {
                string p = Path.GetFullPath(path).TrimEnd('\\') + "\\", f = Path.GetFullPath(folder).TrimEnd('\\') + "\\";
                return p.StartsWith(f, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        bool Fail(string why) { SetStatus(why); MessageBox.Show(this, why, "Kakuna's Recomp", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }

        void Launch()
        {
            if (busy) { SetStatus("Espere a atualização terminar."); return; }
            if (running != null && !running.HasExited) { SetStatus("O jogo já está aberto."); return; }
            if (!Ready()) return;
            SaveIni();
            Directory.CreateDirectory(dataDir.Text.Trim());
            Directory.CreateDirectory(cacheDir.Text.Trim());
            var notes = new List<string>();
            try
            {
                if (graphics.SelectedIndex == 0) notes.Add("perfil Desempenho: " + (ApplyProfile(dataDir.Text.Trim()) == 1 ? "gravado no settings.ini" : "o settings.ini já estava com ele"));
                else notes.Add("perfil Manual: settings.ini como está");
            }
            catch (Exception ex) { notes.Add("não consegui gravar o perfil Desempenho: " + ex.Message); }
            try { notes.Add(SetModMenu(ModDir(), modMenu.Checked)); }
            catch (Exception ex) { Fail("Não consegui " + (modMenu.Checked ? "ligar" : "desligar") + " o mod menu em bin\\mods: " + ex.Message); return; }

            string exe = Recompiler();
            string args = "run \"" + gameExe.Text.Trim() + "\" --execute --console " + (console.SelectedIndex == 1 ? "series-x" : "series-s");
            string budget = StreamBudget();
            if (budget != null) args += " --stream-budget " + budget;

            string log = null;
            if (writeLog.Checked)
            {
                string logs = Path.Combine(home, "logs");
                Directory.CreateDirectory(logs);
                log = Path.Combine(logs, DateTime.Now.ToString("yyyyMMdd-HHmmss") + (Mix() ? "-mix37.log" : "-mix231.log"));
            }

            var info = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                // A plain file redirect: the recompiler's output costs nothing on the way.
                Arguments = "/d /c \"\"" + exe + "\" " + args + (log != null ? " >> \"" + log + "\" 2>&1" : " > NUL 2>&1") + "\"",
                WorkingDirectory = Path.GetDirectoryName(exe),
                UseShellExecute = false,
                CreateNoWindow = true
            };
            // Only our settings: none left over from the shell this was started from.
            var names = new List<string>();
            foreach (System.Collections.DictionaryEntry kv in info.EnvironmentVariables)
            {
                string k = (string)kv.Key;
                if (k.StartsWith("CLANCY_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)
                    || k.StartsWith("KAKUNA_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)
                    || k.Equals("RUST_LOG", StringComparison.OrdinalIgnoreCase)) names.Add(k);
            }
            foreach (var k in names) info.EnvironmentVariables.Remove(k);
            var settings = Settings();
            foreach (var kv in settings) info.EnvironmentVariables[kv.Key] = kv.Value;
            if (log != null)
            {
                var header = new StringBuilder();
                header.AppendLine("# launcher " + Installed() + " " + BuildLabel() + " " + DateTime.Now.ToString("s"));
                header.AppendLine("# " + RecompilerName());
                foreach (var kv in settings) header.AppendLine("# env " + kv.Key + "=" + kv.Value);
                foreach (var n in notes) header.AppendLine("# " + n);
                header.AppendLine("# args " + args);
                File.WriteAllText(log, header.ToString(), Encoding.UTF8);
            }

            try { running = Process.Start(info); }
            catch (Exception ex) { Fail("Não consegui iniciar: " + ex.Message); return; }

            play.Enabled = update.Enabled = recomp.Enabled = false;
            SetStatus(BuildLabel() + ": jogo iniciando... a primeira vez demora mais (shaders sendo feitos)." + (log != null ? "\nLog: " + log : ""));
            running.EnableRaisingEvents = true;
            running.Exited += delegate
            {
                int code = 0; try { code = running.ExitCode; } catch { }
                BeginInvoke((MethodInvoker)delegate
                {
                    play.Enabled = update.Enabled = recomp.Enabled = true;
                    SetStatus("O jogo fechou." + (code != 0 ? " (código " + code + ")" : "") + (log != null ? "\nLog: " + log : ""));
                });
            };
        }

        // ---- Updates from the project's GitHub Releases ----

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
            var w = new WebClient();
            w.Headers[HttpRequestHeader.UserAgent] = "KakunaLauncher";
            return w;
        }

        // Reads the latest Release: its tag and the download address of KakunaRecomp.zip.
        static bool AskLatest(out string tag, out string url, out string error)
        {
            tag = url = error = null;
            try
            {
                string json;
                using (var w = Client())
                {
                    w.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                    // KAKUNA_RELEASES_API: another address answering as GitHub's latest-release call (for tests).
                    string api = Environment.GetEnvironmentVariable("KAKUNA_RELEASES_API");
                    if (string.IsNullOrEmpty(api)) api = "https://api.github.com/repos/" + Repo + "/releases/latest";
                    json = w.DownloadString(api);
                }
                var t = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                var u = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+/" + Regex.Escape(Asset) + ")\"");
                if (!t.Success) { error = "o GitHub não mostrou nenhuma Release."; return false; }
                if (!u.Success) { error = "a Release " + t.Groups[1].Value + " não tem o " + Asset + "."; return false; }
                tag = t.Groups[1].Value; url = u.Groups[1].Value;
                return true;
            }
            catch (WebException ex)
            {
                var r = ex.Response as HttpWebResponse;
                error = r != null && r.StatusCode == HttpStatusCode.NotFound
                    ? "o repositório ou a Release não foram achados (o repositório precisa ser público)."
                    : "sem conexão com o GitHub (" + ex.Message + ").";
                return false;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        void CheckInBackground()
        {
            var th = new Thread(delegate ()
            {
                string tag, url, error;
                bool ok = AskLatest(out tag, out url, out error);
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!ok) return; // quiet at start: the button says why
                        ShowVersion(tag);
                        if (Newer(tag) && !busy) SetStatus("Tem uma versão nova (" + tag + "). Clique em Atualizar para baixá-la.");
                    });
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        bool Complete()
        {
            foreach (var f in new[] { @"bin\mix\clancy.exe", @"bin\mix\D3D12\D3D12Core.dll", @"bin\larp.exe", @"bin\D3D12\D3D12Core.dll", @"bin\fsr\amd_fidelityfx_loader_dx12.dll" })
                if (!File.Exists(Path.Combine(home, f))) return false;
            return true;
        }

        void RunUpdate()
        {
            if (busy) return;
            if (running != null && !running.HasExited) { SetStatus("Feche o jogo antes de atualizar."); return; }
            if (GameOpen()) { Fail("Feche o jogo antes de atualizar."); return; }
            busy = true;
            play.Enabled = update.Enabled = false;
            SetStatus("Procurando a versão mais recente no GitHub...");
            var th = new Thread(delegate ()
            {
                string tag, url, error;
                if (!AskLatest(out tag, out url, out error))
                {
                    Done("Não consegui verificar atualizações: " + error);
                    return;
                }
                BeginInvoke((MethodInvoker)delegate
                {
                    ShowVersion(tag);
                    if (!Newer(tag) && Complete())
                    {
                        Done(tag == Installed() ? "Você já está na versão mais recente (" + tag + ")."
                            : "A versão instalada (" + Installed() + ") é mais nova que a do GitHub (" + tag + "); nada a baixar.");
                        return;
                    }
                    var ask = unattended ? DialogResult.Yes : MessageBox.Show(this, "Baixar e instalar a versão " + tag + "?\n\nO launcher fecha, copia os arquivos novos e abre de novo. "
                        + "Suas configurações, saves, cache e logs ficam como estão.", "Kakuna's Recomp", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (ask != DialogResult.Yes) { Done("Atualização cancelada."); return; }
                    Download(tag, url);
                });
            });
            th.IsBackground = true;
            th.Start();
        }

        void Done(string message)
        {
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    busy = false;
                    play.Enabled = update.Enabled = true;
                    SetStatus(message);
                });
            }
            catch { }
        }

        void Download(string tag, string url)
        {
            string work = Path.Combine(home, "update");
            string zip = Path.Combine(work, Asset);
            try
            {
                if (Directory.Exists(work)) Directory.Delete(work, true);
                Directory.CreateDirectory(work);
            }
            catch (Exception ex) { Done("Não consegui preparar a pasta update: " + ex.Message); return; }

            var w = Client();
            w.DownloadProgressChanged += delegate (object s, DownloadProgressChangedEventArgs e)
            {
                SetStatus("Baixando " + tag + "... " + e.ProgressPercentage + "% (" + (e.BytesReceived >> 20) + " de " + (e.TotalBytesToReceive >> 20) + " MB)");
            };
            w.DownloadFileCompleted += delegate (object s, System.ComponentModel.AsyncCompletedEventArgs e)
            {
                w.Dispose();
                if (e.Error != null) { Done("O download falhou: " + e.Error.Message); return; }
                SetStatus("Extraindo " + tag + "...");
                var th = new Thread(delegate () { Install(tag, work, zip); });
                th.IsBackground = true;
                th.Start();
            };
            SetStatus("Baixando " + tag + "...");
            w.DownloadFileAsync(new Uri(url), zip);
        }

        void Install(string tag, string work, string zip)
        {
            string unpacked = Path.Combine(work, "novo");
            try
            {
                ZipFile.ExtractToDirectory(zip, unpacked);
                File.Delete(zip);
                // A zip made with one folder at its top: use that folder.
                if (!File.Exists(Path.Combine(unpacked, "KakunaLauncher.exe")))
                {
                    var dirs = Directory.GetDirectories(unpacked);
                    if (dirs.Length == 1 && Directory.GetFiles(unpacked).Length == 0) unpacked = dirs[0];
                }
                if (!File.Exists(Path.Combine(unpacked, "KakunaLauncher.exe")) || !File.Exists(Path.Combine(unpacked, "bin", "mix", "clancy.exe")))
                {
                    Done("O " + Asset + " baixado não tem o launcher e o bin\\mix\\clancy.exe. Nada foi trocado.");
                    return;
                }
                File.WriteAllText(Path.Combine(unpacked, "version.txt"), tag + Environment.NewLine);
            }
            catch (Exception ex) { Done("Não consegui extrair o " + Asset + ": " + ex.Message + ". Nada foi trocado."); return; }

            // The copy runs after this launcher closes (it cannot replace its own exe while open).
            int pid = Process.GetCurrentProcess().Id;
            string script = Path.Combine(Path.GetTempPath(), "kakuna-atualizar-" + pid + ".cmd");
            var s = new StringBuilder();
            s.AppendLine("@echo off");
            s.AppendLine("chcp 65001 >nul");
            s.AppendLine("set \"DEST=" + home + "\"");
            s.AppendLine("set \"NEW=" + unpacked + "\"");
            s.AppendLine(":wait");
            s.AppendLine("tasklist /FI \"PID eq " + pid + "\" /NH | find \"" + pid + "\" >nul");
            s.AppendLine("if not errorlevel 1 (ping -n 2 127.0.0.1 >nul & goto wait)");
            // The shader replacements are mirrored (old ones removed); the rest is copied over, so launcher.ini,
            // the mods in bin\mods, logs and anything else of the user's stay.
            foreach (var mirror in new[] { @"bin\shader-replace", @"bin\mix\shader-replace" })
            {
                s.AppendLine("if exist \"%NEW%\\" + mirror + "\" robocopy \"%NEW%\\" + mirror + "\" \"%DEST%\\" + mirror + "\" /MIR /R:5 /W:1 /NFL /NDL /NJH /NJS /NP >nul");
                s.AppendLine("if errorlevel 8 goto fail");
            }
            // The mod menu's settings are the player's once it has them.
            s.AppendLine("if exist \"%DEST%\\bin\\mods\\Kerosene\\settings.ini\" del /q \"%NEW%\\bin\\mods\\Kerosene\\settings.ini\" 2>nul");
            s.AppendLine("robocopy \"%NEW%\" \"%DEST%\" /E /R:5 /W:1 /NFL /NDL /NJH /NJS /NP >nul");
            s.AppendLine("if errorlevel 8 goto fail");
            s.AppendLine("rmdir /s /q \"%DEST%\\update\"");
            s.AppendLine("start \"\" \"%DEST%\\KakunaLauncher.exe\" --atualizado");
            s.AppendLine("(goto) 2>nul & del \"%~f0\"");
            s.AppendLine(":fail");
            // This script runs without a window: the message gets one of its own.
            s.AppendLine("start \"Kakuna's Recomp\" cmd /c \"echo A atualizacao nao conseguiu copiar os arquivos novos. & echo Feche o jogo e o launcher e clique em Atualizar de novo. & pause\"");
            s.AppendLine("(goto) 2>nul & del \"%~f0\"");
            try
            {
                File.WriteAllText(script, s.ToString(), new UTF8Encoding(false));
                Process.Start(new ProcessStartInfo
                {
                    FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                    Arguments = "/d /c \"\"" + script + "\"\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            catch (Exception ex) { Done("Não consegui iniciar a cópia: " + ex.Message); return; }

            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    SetStatus("Instalando " + tag + "... o launcher vai abrir de novo.");
                    SaveIni();
                    Application.Exit();
                });
            }
            catch { }
        }
    }
}
