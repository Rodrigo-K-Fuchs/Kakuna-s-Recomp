// Kakuna's Recomp launcher: picks the game's folder and executable, a few settings, and starts
// one of two recompilers with them: Kakuna Mix (our fusion, bin\larp.exe) or Clancy as it ships
// (bin\clancy\clancy.exe, no setting of ours). Settings are kept in launcher.ini next to this program;
// each recompiler has its own saves and cache folders.
// Nothing is written into the game's folder.
// "Atualizar" asks GitHub for the latest Release of the project, downloads its KakunaRecomp.zip
// and, once this launcher has closed, copies it over this folder (launcher.ini, the saves, the
// cache and the logs are left as they are), then opens the launcher again.
// Built with the C# compiler that comes with Windows (.NET Framework 4.5 or later): see build.cmd.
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
[assembly: System.Reflection.AssemblyVersion("2.3.2.0")]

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
            Application.Run(new LauncherForm(Array.IndexOf(args, "--jogar") >= 0, Array.IndexOf(args, "--atualizado") >= 0,
                Array.IndexOf(args, "--atualizar") >= 0));
        }
    }

    class LauncherForm : Form
    {
        const string Repo = "Rodrigo-K-Fuchs/Kakuna-s-Recomp";
        const string Asset = "KakunaRecomp.zip";

        readonly string home = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        readonly string iniPath;
        readonly Dictionary<string, string> ini = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        TextBox gameDir, gameExe, dataDir, cacheDir;
        ComboBox recomp, console, graphics, streaming;
        // The saves and cache folders of each recompiler (0 Kakuna Mix, 1 Clancy); the boxes show the chosen one's.
        readonly string[] dataDirs = new string[2], cacheDirs = new string[2];
        int shown;
        CheckBox lodCut, lightTriggers, writeLog, dred, fsr31, cardTimes, lightLighting;
        Label status, versionLabel;
        Button play, update;
        Process running;
        volatile bool busy;
        string latestTag, latestUrl;

        readonly bool unattended;

        public LauncherForm(bool autoPlay, bool justUpdated, bool updateNow)
        {
            unattended = updateNow;
            iniPath = Path.Combine(home, "launcher.ini");
            LoadIni();

            Text = "Kakuna's Recomp";
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(660, 770);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 3, AutoSize = false };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            Controls.Add(layout);

            var which = new Label { Text = "Recompilador", Font = new Font(Font, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 6) };
            layout.Controls.Add(which, 0, 0); layout.SetColumnSpan(which, 3);
            layout.RowCount = 1;
            recomp = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380 };
            recomp.Items.AddRange(new object[] { "Kakuna Mix (a nossa fusão, com os ajustes abaixo)", "Clancy seco (como o Clancy vem, sem ajustes nossos)" });
            shown = Get("recomp", "mix") == "clancy" ? 1 : 0;
            dataDirs[0] = Get("data_dir", Path.Combine(LocalApp(), "data-larp"));
            cacheDirs[0] = Get("cache_dir", Path.Combine(LocalApp(), "cache-larp"));
            dataDirs[1] = Get("data_dir_clancy", Path.Combine(LocalApp(), "data-clancy"));
            cacheDirs[1] = Get("cache_dir_clancy", Path.Combine(LocalApp(), "cache-clancy"));
            AddRow(layout, "Qual usar", recomp);

            var title = new Label { Text = "Arquivos do jogo", Font = new Font(Font, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 14, 0, 6) };
            AddFull(layout, title);

            gameDir = PathRow(layout, "Pasta do jogo", Get("game_dir", ""), true, "Escolha a pasta com os arquivos do jogo");
            gameExe = PathRow(layout, "Executável do jogo", Get("game_exe", ""), false, "Escolha o executável do jogo (.exe)");
            dataDir = PathRow(layout, "Pasta dos saves", dataDirs[shown], true, "Onde os saves ficam (cada recompilador tem a sua)");
            cacheDir = PathRow(layout, "Pasta do cache", cacheDirs[shown], true, "Onde ficam os shaders traduzidos (alguns GB; cada recompilador tem a sua)");

            var gfx = new Label { Text = "Configurações", Font = new Font(Font, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 14, 0, 6) };
            AddFull(layout, gfx);

            console = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
            console.Items.AddRange(new object[] { "Series S (recomendado, placas de 8 GB)", "Series X (placas de 12 GB ou mais)" });
            console.SelectedIndex = Get("console", "series-s") == "series-x" ? 1 : 0;
            AddRow(layout, "Perfil do console", console);

            graphics = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380 };
            graphics.Items.AddRange(new object[] { "Desempenho (mais fps; texturas e sombras um nível abaixo)", "Manual (fica o que você escolher no F10)" });
            graphics.SelectedIndex = Get("graphics", "desempenho") == "manual" ? 1 : 0;
            AddRow(layout, "Perfil gráfico", graphics);

            streaming = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380 };
            streaming.Items.AddRange(new object[] { "A do jogo (~4 GB: itens, roupas e interiores carregam)", "3 GB (meio-termo)", "Automática (2,4 GB: menos memória, faltam itens e animações)", "2,5 GB só nas categorias (menos memória, itens carregam)" });
            string sb = Get("stream", "cat2500");
            streaming.SelectedIndex = sb == "cat2500" ? 3 : sb == "auto" ? 2 : sb == "3000" ? 1 : 0;
            AddRow(layout, "Memória de streaming", streaming);

            lightLighting = Check(layout, "Iluminação leve no perfil Desempenho (mais fps nas cenas pesadas)", Get("light_lighting", "0") == "1");
            lodCut = Check(layout, "Corte de LOD (mais fps; objetos distantes com menos detalhe)", Get("lod_cut", "1") == "1");
            lightTriggers = Check(layout, "Gatilhos leves (contam como apertados até o fim a 60% do curso)", Get("light_triggers", "1") == "1");
            writeLog = Check(layout, "Gravar log (pasta logs, para enviar em caso de problema)", Get("log", "1") == "1");
            dred = Check(layout, "Diagnóstico de travamento da placa (DRED; custa um pouco de fps)", Get("dred", "0") == "1");
            fsr31 = Check(layout, "FSR 3.1 em vez do FSR 4 (mais leve nas placas RX 5000, 6000 e 7000)", Get("fsr31", "1") == "1");
            cardTimes = Check(layout, "Medir no log o tempo da placa por etapa (para análise de fps)", Get("card_times", "0") == "1");
            var f10 = new Label
            {
                Text = "FSR, geração de quadros, teclado e mouse, FOV e o resto ficam no menu F10, dentro do jogo.\n" +
                    "No perfil Desempenho o launcher regrava as opções gráficas dele a cada Jogar; para manter\n" +
                    "o que você mudar no F10, escolha Manual.",
                AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(0, 6, 0, 0)
            };
            AddRow(layout, "", f10);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 16, 0, 0) };
            play = new Button { Text = "Jogar", Width = 130, Height = 38, Font = new Font(Font.FontFamily, 11f, FontStyle.Bold) };
            update = new Button { Text = "Atualizar", Width = 130, Height = 38 };
            play.Click += delegate { Launch(); };
            update.Click += delegate { RunUpdate(); };
            buttons.Controls.Add(play); buttons.Controls.Add(update);
            AddFull(layout, buttons);

            versionLabel = new Label { AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(0, 6, 0, 0) };
            AddFull(layout, versionLabel);
            status = new Label { AutoSize = false, Dock = DockStyle.Fill, Height = 60, ForeColor = SystemColors.GrayText };
            AddFull(layout, status);

            ShowVersion(null);
            SetStatus(justUpdated ? "Atualizado para a versão " + Installed() + "."
                : File.Exists(Recompiler()) ? "Pronto." : "Não achei " + RecompilerName() + " ao lado do launcher. Clique em Atualizar para baixá-lo.");

            recomp.SelectedIndex = shown;
            ShowRecomp(false);
            recomp.SelectedIndexChanged += delegate { ShowRecomp(true); };
            gameDir.TextChanged += delegate { GuessExe(); };
            FormClosing += delegate { SaveIni(); };
            if (autoPlay) Shown += delegate { Launch(); };
            else if (updateNow) Shown += delegate { RunUpdate(); };
            else Shown += delegate { CheckInBackground(); };
        }

        static string LocalApp() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KakunaRecomp"); }
        bool Clancy() { return recomp != null && recomp.SelectedIndex == 1; }
        string Recompiler() { return Clancy() ? Path.Combine(home, "bin", "clancy", "clancy.exe") : Path.Combine(home, "bin", "larp.exe"); }
        string RecompilerName() { return Clancy() ? "bin\\clancy\\clancy.exe" : "bin\\larp.exe"; }

        // Shows the chosen recompiler's folders (keeping what was typed for the other) and our settings for Kakuna Mix only.
        void ShowRecomp(bool say)
        {
            dataDirs[shown] = dataDir.Text.Trim();
            cacheDirs[shown] = cacheDir.Text.Trim();
            shown = recomp.SelectedIndex;
            dataDir.Text = dataDirs[shown];
            cacheDir.Text = cacheDirs[shown];
            lodCut.Enabled = lightTriggers.Enabled = dred.Enabled = fsr31.Enabled = lightLighting.Enabled = cardTimes.Enabled = graphics.Enabled = streaming.Enabled = !Clancy();
            if (say && !busy) SetStatus(File.Exists(Recompiler()) ? (Clancy() ? "Clancy seco: roda como o Clancy vem, sem os ajustes abaixo." : "Pronto.")
                : "Não achei " + RecompilerName() + ". Clique em Atualizar para baixar a versão completa.");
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

        // Whether a Release tag (vX.Y.Z) is newer than the installed version; a tag that does not read as a
        // version counts as newer when it differs, as before.
        bool Newer(string tag)
        {
            Version a, b;
            if (Version.TryParse(tag.TrimStart('v', 'V'), out a) && Version.TryParse(Installed().TrimStart('v', 'V'), out b)) return a > b;
            return tag != Installed();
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
            var lines = new List<string> {
                "# Kakuna's Recomp launcher",
                "game_dir=" + gameDir.Text.Trim(), "game_exe=" + gameExe.Text.Trim(),
                "recomp=" + (Clancy() ? "clancy" : "mix"),
                "data_dir=" + DataOf(0), "cache_dir=" + CacheOf(0),
                "data_dir_clancy=" + DataOf(1), "cache_dir_clancy=" + CacheOf(1),
                "console=" + (console.SelectedIndex == 1 ? "series-x" : "series-s"),
                "graphics=" + (graphics.SelectedIndex == 1 ? "manual" : "desempenho"),
                "stream=" + (streaming.SelectedIndex == 3 ? "cat2500" : streaming.SelectedIndex == 2 ? "auto" : streaming.SelectedIndex == 1 ? "3000" : "jogo"),
                "lod_cut=" + B(lodCut), "light_triggers=" + B(lightTriggers), "log=" + B(writeLog), "dred=" + B(dred), "fsr31=" + B(fsr31), "card_times=" + B(cardTimes), "light_lighting=" + B(lightLighting)
            };
            try { File.WriteAllLines(iniPath, lines.ToArray(), Encoding.UTF8); } catch { }
        }
        static string B(CheckBox c) { return c.Checked ? "1" : "0"; }
        string DataOf(int i) { return i == shown ? dataDir.Text.Trim() : dataDirs[i]; }
        string CacheOf(int i) { return i == shown ? cacheDir.Text.Trim() : cacheDirs[i]; }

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

        void AddRow(TableLayoutPanel t, string label, Control c)
        {
            int row = t.RowCount++;
            t.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 7, 6, 0) }, 0, row);
            t.Controls.Add(c, 1, row);
            t.SetColumnSpan(c, 2);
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

        // The settings measured on an 8 GB card (RX 6650 XT, December 2026). The stream budget is
        // left to larp (automatic): a lower one starves streaming and the game can stop.
        Dictionary<string, string> Settings()
        {
            var e = new Dictionary<string, string>();
            if (Clancy())
            {
                // Clancy as it ships: only where the game, the saves, the cache, its replacement shaders and FSR are.
                string bin = Path.GetDirectoryName(Recompiler());
                e["CLANCY_GAME_DIR"] = gameDir.Text.Trim();
                e["CLANCY_DATA_DIR"] = dataDir.Text.Trim();
                e["CLANCY_CACHE_DIR"] = cacheDir.Text.Trim();
                e["CLANCY_SHADER_REPLACE"] = Path.Combine(bin, "shader-replace");
                e["CLANCY_FSR_PATH"] = Path.Combine(home, "bin", "fsr");
                return e;
            }
            // Clancy's two fixes for the card stopping as the world first loads (Kakuna Mix ports them, off by default).
            e["LARP_ALIAS_INIT"] = "1"; e["LARP_SKIP_UNBUILT_RT"] = "1";
            if (lodCut.Checked)
            {
                e["LARP_LOD_SCALE"] = "0.35"; e["LARP_SMALL_CULL"] = "2.5"; e["LARP_VEHICLE_LOD_BIAS"] = "0.5";
            }
            if (lightTriggers.Checked) e["LARP_TRIGGER_FULL"] = "0.6";
            if (dred.Checked) e["LARP_D3D12_DRED"] = "1";
            // FSR 4 is made for RDNA 4: the runtime also runs it on the older cards (4.1.2 on an RX 6650 XT), where
            // its network costs more of the card's time than FSR 3.1. Both are runtime-only: no pipeline is made again.
            if (fsr31.Checked) e["LARP_FSR_VERSION"] = "3.1";
            // The card's time summed by what ran and by render phase, beside the frame line (only worth it with the log).
            if (cardTimes.Checked && writeLog.Checked) e["LARP_CARD_TIMES"] = "1";
            // Desempenho: a smaller cache of unused mip levels on the card (the default is 1/24 of its target, ~230 MB on 8 GB).
            if (Performance()) e["LARP_KEPT_MIPS_MB"] = "128";
            // "2,5 GB só nas categorias": the stream budget lowers the title's category budgets only, and its
            // total pool stays its own, so the loads no category can thin (item wheel, masks, interiors) still come.
            if (streaming.SelectedIndex == 3) e["LARP_STREAM_CATEGORIES_ONLY"] = "1";
            e["LARP_GAME_DIR"] = gameDir.Text.Trim();
            e["LARP_DATA_DIR"] = dataDir.Text.Trim();
            e["LARP_CACHE_DIR"] = cacheDir.Text.Trim();
            return e;
        }

        bool Performance() { return !Clancy() && graphics.SelectedIndex == 0; }

        // The title's stream pool budget (larp's --stream-budget, MB). On a card under 10 GB larp lowers the title's own
        // (3977 MB as a Series S) to a third of the card's budget (2459 MB on 8 GB). There the pool sat full all the
        // time and larp refused the title's loads 40 to 130 million times a minute, in 1.3.1 and 1.4 alike: the
        // item wheel's pictures, masks, interiors' models and even animations never came, so Jason could stay
        // stuck in a pose. 4000 is not below the title's own, so larp leaves the title's budget as it is.
        // 2500 with LARP_STREAM_CATEGORIES_ONLY lowers the categories alone (the pool stays 3977 MB).
        string StreamBudget()
        {
            if (Clancy()) return null;
            switch (streaming.SelectedIndex)
            {
                case 0: return "4000";
                case 1: return "3000";
                case 3: return "2500";
                default: return null;
            }
        }

        // The Desempenho profile (fusion 1.4, RX 6650 XT 8 GB, December 2026). The card's own memory in use sat
        // ~600 MB over the budget Windows gives it, and the frame rate falls with that; texture detail one level
        // down is what larp's guide asks of 8 GB cards. The rest trims the sun shadows and effects that cost the
        // most for what they show; global illumination, lighting, particles, the upscaler (FSR, as the game
        // asks) and the frame-rate cap stay the game's. Grass is left alone: the LOD cut scales it already.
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
            // Ray tracing: the structures held ~570 MB of the card and the frame waited on the GPU 20-34 ms
            // once the card's memory went over budget (December 2026 log); the ray-traced shadows of the sun
            // and local lights and the structures' quality go to low, the moving and distant ones stay the game's.
            new[] { "untested", "bvh_quality", "low" },
            new[] { "untested", "rt_directional_shadows", "low" },
            new[] { "untested", "rt_local_shadows", "low" },
        };

        // "Iluminação leve" (phase 2 of the fps study, RX 6650 XT, 17 December 2026). LARP_CARD_TIMES put the game's
        // lighting phase at 10.6 ms a frame where the game held 30 fps and 18.1 ms where it fell under 28: half of
        // what the heavy scenes add, and the ray-traced shadows run inside it (their own phases never show). These
        // are what the lighting phase draws with: its quality, global illumination, the moving objects' ray-traced
        // shadows, the screen-space samples, subsurface scattering and soft shadows. Off, each goes back to what
        // the Desempenho profile leaves it (the game's own, soft shadows medium). { section, key, on, off }.
        static readonly string[][] LightLighting = {
            new[] { "untested", "lighting_quality", "low", "default" },
            new[] { "untested", "global_illumination_quality", "low", "default" },
            new[] { "untested", "rt_dynamic_shadows", "off", "default" },
            new[] { "untested", "ssro_sample_count", "1", "default" },
            new[] { "untested", "subsurface_scatter_quality", "low", "default" },
            new[] { "untested", "shadow_soft_shadows", "low", "medium" },
        };

        // Writes the profile into the game's settings.ini under the saves folder (<saves>\<title id>\settings.ini),
        // the file the F10 menu writes too. Only the profile's keys change; the rest of the file stays as it is.
        static int ApplyProfile(string data, bool light)
        {
            var files = new List<string>();
            foreach (var d in Directory.GetDirectories(data))
                if (File.Exists(Path.Combine(d, "settings.ini"))) files.Add(Path.Combine(d, "settings.ini"));
            if (files.Count == 0)
            {
                string title = Path.Combine(data, "7952987A");
                Directory.CreateDirectory(title);
                files.Add(Path.Combine(title, "settings.ini"));
            }
            foreach (var path in files)
            {
                byte[] raw = File.Exists(path) ? File.ReadAllBytes(path) : new byte[0];
                bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
                string text = new UTF8Encoding(false).GetString(raw, bom ? 3 : 0, raw.Length - (bom ? 3 : 0));
                string nl = text.Length == 0 || text.Contains("\r\n") ? "\r\n" : "\n";
                var lines = new List<string>(text.Replace("\r\n", "\n").Split('\n'));
                if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
                foreach (var p in Profile) SetKey(lines, p[0], p[1], p[2]);
                foreach (var p in LightLighting) SetKey(lines, p[0], p[1], light ? p[2] : p[3]);
                string written = string.Join(nl, lines.ToArray()) + nl;
                if (written != text) File.WriteAllText(path, written, new UTF8Encoding(bom));
            }
            return files.Count;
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

        bool Ready()
        {
            string dir = gameDir.Text.Trim(), exe = gameExe.Text.Trim(), data = dataDir.Text.Trim(), cache = cacheDir.Text.Trim();
            if (!File.Exists(Recompiler())) return Fail("Não achei o recompilador em " + RecompilerName() + ". Clique em Atualizar para baixá-lo.");
            if (!File.Exists(Path.Combine(Path.GetDirectoryName(Recompiler()), "D3D12", "D3D12Core.dll"))) return Fail("Falta o D3D12Core.dll ao lado de " + RecompilerName() + ". Clique em Atualizar para baixar a versão completa.");
            if (!Directory.Exists(dir)) return Fail("Escolha a pasta do jogo.");
            if (!File.Exists(exe)) return Fail("Escolha o executável do jogo.");
            if (data.Length == 0 || cache.Length == 0) return Fail("Escolha as pastas dos saves e do cache.");
            if (Inside(data, dir) || Inside(cache, dir)) return Fail("Os saves e o cache não podem ficar dentro da pasta do jogo: o launcher não escreve nada nela.");
            if (!File.Exists(Path.Combine(Environment.SystemDirectory, "vcruntime140_1.dll")))
                return Fail("Falta o Visual C++ Redistributable (x64) da Microsoft. Instale-o pelo site da Microsoft e tente de novo.");
            if (GameOpen()) return Fail("O jogo já está aberto.");
            return true;
        }

        static bool GameOpen() { return Process.GetProcessesByName("larp").Length > 0 || Process.GetProcessesByName("clancy").Length > 0; }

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
            string profileNote = null;
            if (Performance())
            {
                try { profileNote = "perfil Desempenho" + (lightLighting.Checked ? " com iluminação leve" : "") + " gravado em " + ApplyProfile(dataDir.Text.Trim(), lightLighting.Checked) + " settings.ini"; }
                catch (Exception ex) { profileNote = "não consegui gravar o perfil Desempenho: " + ex.Message; }
            }

            string exe = Recompiler();
            string args = "run \"" + gameExe.Text.Trim() + "\" --execute --console " + (console.SelectedIndex == 1 ? "series-x" : "series-s");
            string budget = StreamBudget();
            if (budget != null) args += " --stream-budget " + budget;

            string log = null;
            if (writeLog.Checked)
            {
                string logs = Path.Combine(home, "logs");
                Directory.CreateDirectory(logs);
                log = Path.Combine(logs, DateTime.Now.ToString("yyyyMMdd-HHmmss") + (Clancy() ? "-clancy.log" : "-jogo.log"));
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
                if (k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)
                    || k.StartsWith("CLANCY_", StringComparison.OrdinalIgnoreCase)
                    || k.Equals("RUST_LOG", StringComparison.OrdinalIgnoreCase)) names.Add(k);
            }
            foreach (var k in names) info.EnvironmentVariables.Remove(k);
            var settings = Settings();
            foreach (var kv in settings) info.EnvironmentVariables[kv.Key] = kv.Value;
            if (log != null)
            {
                var header = new StringBuilder();
                header.AppendLine("# launcher " + Installed() + " " + (Clancy() ? "Clancy seco" : "Kakuna Mix") + " " + DateTime.Now.ToString("s"));
                foreach (var kv in settings) header.AppendLine("# env " + kv.Key + "=" + kv.Value);
                if (profileNote != null) header.AppendLine("# " + profileNote);
                header.AppendLine("# args " + args);
                File.WriteAllText(log, header.ToString(), Encoding.UTF8);
            }

            try { running = Process.Start(info); }
            catch (Exception ex) { Fail("Não consegui iniciar: " + ex.Message); return; }

            play.Enabled = update.Enabled = recomp.Enabled = false;
            SetStatus((Clancy() ? "Clancy seco" : "Kakuna Mix") + ": jogo iniciando... a primeira vez demora mais (shaders sendo feitos)." + (log != null ? "\nLog: " + log : ""));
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
                        latestTag = tag; latestUrl = url;
                        ShowVersion(tag);
                        if (Newer(tag) && !busy) SetStatus("Tem uma versão nova (" + tag + "). Clique em Atualizar para baixá-la.");
                    });
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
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
                    latestTag = tag; latestUrl = url;
                    ShowVersion(tag);
                    bool complete = File.Exists(Path.Combine(home, "bin", "larp.exe")) && File.Exists(Path.Combine(home, "bin", "D3D12", "D3D12Core.dll"))
                        && File.Exists(Path.Combine(home, "bin", "clancy", "clancy.exe"));
                    if (!Newer(tag) && complete)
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
                if (!File.Exists(Path.Combine(unpacked, "KakunaLauncher.exe")) || !File.Exists(Path.Combine(unpacked, "bin", "larp.exe")))
                {
                    Done("O " + Asset + " baixado não tem o launcher e o bin\\larp.exe. Nada foi trocado.");
                    return;
                }
                File.WriteAllText(Path.Combine(unpacked, "version.txt"), tag + Environment.NewLine);
            }
            catch (Exception ex) { Done("Não consegui extrair o " + Asset + ": " + ex.Message + ". Nada foi trocado."); return; }

            // The copy runs after this launcher closes (it cannot replace its own exe while open).
            string script = Path.Combine(Path.GetTempPath(), "kakuna-atualizar-" + Process.GetCurrentProcess().Id + ".cmd");
            int pid = Process.GetCurrentProcess().Id;
            var s = new StringBuilder();
            s.AppendLine("@echo off");
            s.AppendLine("chcp 65001 >nul");
            s.AppendLine("set \"DEST=" + home + "\"");
            s.AppendLine("set \"NEW=" + unpacked + "\"");
            s.AppendLine(":wait");
            s.AppendLine("tasklist /FI \"PID eq " + pid + "\" /NH | find \"" + pid + "\" >nul");
            s.AppendLine("if not errorlevel 1 (ping -n 2 127.0.0.1 >nul & goto wait)");
            // The shader replacements are mirrored (old ones removed); the rest is copied over,
            // so launcher.ini, controls.ini, logs and anything else of the user's stay.
            s.AppendLine("robocopy \"%NEW%\\bin\\shader-replace\" \"%DEST%\\bin\\shader-replace\" /MIR /R:5 /W:1 /NFL /NDL /NJH /NJS /NP >nul");
            s.AppendLine("if errorlevel 8 goto fail");
            s.AppendLine("if exist \"%NEW%\\bin\\clancy\\shader-replace\" robocopy \"%NEW%\\bin\\clancy\\shader-replace\" \"%DEST%\\bin\\clancy\\shader-replace\" /MIR /R:5 /W:1 /NFL /NDL /NJH /NJS /NP >nul");
            s.AppendLine("if errorlevel 8 goto fail");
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
