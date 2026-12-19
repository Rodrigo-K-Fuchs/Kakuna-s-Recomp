using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Kakuna
{
    // Reads local logs only. Keep the original measurement windows and phase boundary.
    internal static class Bench
    {
        class Window
        {
            public double Start, Seconds, Frames, P99;
            public double Light = -1, ProgramMs = -1;
            public bool ExactLight;
            public double? Over;
            public double Draws, Wait = -1, Busy = -1;
        }
        class Run
        {
            public List<Window> Rows = new List<Window>();
            public double Duration;
            public string Name;
            public string Options;
            public bool Estimated;
            public double? Held;
            public int Refused;
        }
        static readonly Regex ANSI = new Regex(@"\x1b\[[0-9;]*m", RegexOptions.Compiled);
        static readonly Regex Times = new Regex(@"times between presents over (\d+) frames: .*?99th ([\d.]+),.*?total interval (\d+) us");
        static readonly Regex WithoutTotal = new Regex(@"times between presents over (\d+) frames: .*?99th ([\d.]+),");
        static readonly Regex Rate = new Regex(@"([\d.]+) fps, [\d.]+ ms/frame ");
        static readonly Regex Held = new Regex(@"held_mib=(?:Some\()?(\d+)|card memory: (\d+) MB of the card's own reserved for this process");
        static readonly Regex Lights = new Regex(@"phase 1: lighting ([\d.]+) \(");
        static readonly Regex Sample = new Regex(@"Kakuna lighting sample phase_ms=([\d.]+) program_ms=([\d.]+) all_phases_ms=[\d.]+ .*?spans=(\d+) frames=(\d+)");
        static readonly Regex Target = new Regex(@"compute 39f0e9aeb156a61c ([\d.]+) ms");
        static readonly Regex Work = new Regex(@"([\d.]+) ms on the GPU;.*?\), (\d+) draws/frame;.*?about (\d+)% busy");
        static readonly Regex Card = new Regex(@"the card's own in use (\d+) MB of a budget of (\d+) MB");
        static readonly Regex Memory = new Regex(@"used_mib=(\d+) budget_mib=(\d+)");
        static double Value(Match m, int i) { return double.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture); }

        static void DiscardIncomplete(Run run)
        {
            int i=run.Rows.Count-1;
            if (i>=0 && run.Rows[i].Seconds==0) run.Rows.RemoveAt(i);
        }

        static Run Read(string path)
        {
            var run = new Run {Name = Path.GetFileName(path)};
            double? over = null;
            var opts = new SortedDictionary<string,string>();
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(f)) {
                string raw;
                while ((raw = reader.ReadLine()) != null) {
                    if ((raw.StartsWith("# env LARP_") || raw.StartsWith("# env KAKUNA_") || raw.StartsWith("# env CLANCY_")) && !raw.Contains("_DIR=") && !raw.Contains("_PATH=") && !raw.Contains("_SHADER_REPLACE=")) {
                        int eq = raw.IndexOf('=');
                        if (eq > 0) {
                            string key = raw.Substring(6, eq-6);
                            opts[key] = raw.Substring(eq+1);
                        }
                    }
                    if (raw.StartsWith("# args ") && raw.Contains("--console ")) opts["console"] = raw.Substring(raw.IndexOf("--console "));
                    if (raw.Contains("held_mib=") || raw.Contains("reserved for this process")) {
                        Match held = Held.Match(ANSI.Replace(raw,""));
                        if (held.Success) run.Held = Value(held,held.Groups[1].Success ? 1 : 2);
                    }
                    if (raw.Contains("Kakuna DXGI reservation refused")) run.Refused++;
                    if (raw.Contains("adaptive VRAM:")) {
                        Match mem=Memory.Match(ANSI.Replace(raw,""));
                        if(mem.Success && Value(mem,2)>0) over=Value(mem,1)-Value(mem,2);
                    }
                    if (run.Rows.Count>0 && raw.Contains("Kakuna lighting breakdown")) {
                        Match target=Target.Match(ANSI.Replace(raw,""));
                        if(target.Success) {
                            Window last=run.Rows[run.Rows.Count-1];
                            if(!last.ExactLight) last.ProgramMs=Math.Max(last.ProgramMs,0)+Value(target,1);
                        }
                    }
                    if (run.Rows.Count>0 && raw.Contains("Kakuna lighting sample")) {
                        Match sample=Sample.Match(ANSI.Replace(raw,""));
                        if(sample.Success && Value(sample,4)>0) {
                            Window last=run.Rows[run.Rows.Count-1];
                            last.ExactLight=true;
                            last.Light=Value(sample,1)>0 ? Value(sample,1) : -1;
                            last.ProgramMs=Value(sample,3)>0 ? Value(sample,2) : -1;
                        }
                    }
                    if (raw.Contains("times between presents over ")) {
                        // Clancy 1.10 reports frames here and the same window's rounded FPS
                        // in the following headline. Keep the provisional row for lighting data.
                        DiscardIncomplete(run);
                        string clean=ANSI.Replace(raw,"");
                        Match m = Times.Match(clean);
                        bool exact = m.Success;
                        if (!exact && !clean.Contains("total interval")) m=WithoutTotal.Match(clean);
                        if (!m.Success || Value(m,1)<=0 || (exact && Value(m,3)<=0)) continue;
                        var row = new Window {Start=run.Duration, Seconds=exact ? Value(m,3)/1000000 : 0, Frames=Value(m,1), P99=Value(m,2), Over=over};
                        run.Rows.Add(row);
                        run.Duration += row.Seconds;
                    }
                    if (run.Rows.Count > 0 && raw.Contains("draws/frame;")) {
                        Window pending=run.Rows[run.Rows.Count-1];
                        if (pending.Seconds==0) {
                            Match rate=Rate.Match(ANSI.Replace(raw,""));
                            if(!rate.Success || Value(rate,1)<=0) { DiscardIncomplete(run); continue; }
                            pending.Seconds=pending.Frames/Value(rate,1);
                            run.Duration+=pending.Seconds;
                            run.Estimated=true;
                        }
                        Match work = Work.Match(ANSI.Replace(raw,""));
                        if (work.Success) {
                            Window row = run.Rows[run.Rows.Count-1];
                            row.Wait=Value(work,1);
                            row.Draws=Value(work,2);
                            row.Busy=Value(work,3);
                        }
                    }
                    if (run.Rows.Count > 0 && raw.Contains("the card's own in use")) {
                        Match mem=Card.Match(ANSI.Replace(raw,""));
                        if (mem.Success && Value(mem,2)>0) run.Rows[run.Rows.Count-1].Over=Value(mem,1)-Value(mem,2);
                    }
                    if (run.Rows.Count > 0 && raw.Contains("by render phase")) {
                        var m = Lights.Match(ANSI.Replace(raw,""));
                        if (m.Success && !run.Rows[run.Rows.Count-1].ExactLight) run.Rows[run.Rows.Count-1].Light=Value(m,1);
                    }
                }
            }
            DiscardIncomplete(run);
            var config = new StringBuilder();
            foreach (var kv in opts) config.AppendLine(kv.Key+"="+kv.Value);
            run.Options=config.ToString();
            if (run.Rows.Count==0) throw new InvalidDataException("Não encontrei tempos de apresentação em " + run.Name);
            return run;
        }

        static double Median(List<double> a)
        {
            a.Sort();
            return (a[a.Count/2]+a[(a.Count-1)/2])/2;
        }

        static string Edges(Run run, double start, double length)
        {
            if (length < 120) return "";
            double span = Math.Min(180, Math.Floor(length / 3));
            double last = start + length - span;
            double early = 0, late = 0, firstDraws = 0, lastDraws = 0;
            foreach (var row in run.Rows)
            {
                double end = row.Start + row.Seconds;
                double a = Math.Max(0, Math.Min(end,start+span) - Math.Max(row.Start,start));
                double b = Math.Max(0, Math.Min(end,last+span) - Math.Max(row.Start,last));
                early += a * row.Frames / row.Seconds;
                late += b * row.Frames / row.Seconds;
                firstDraws += a * row.Draws;
                lastDraws += b * row.Draws;
            }
            return string.Format("\nInício e fim ({0:F0} s cada)   {1:F2} → {2:F2} FPS   |   {3:F0} → {4:F0} chamadas/quadro",
                span, early/span, late/span, firstDraws/span, lastDraws/span);
        }

        static string Summary(Run run, double start, double length)
        {
            double seconds=0, frames=0, near=0, litSeconds=0, litFrames=0;
            var p99=new List<double>();
            var lights=new List<double>();
            var target=new List<double>();
            var pressure=new List<double>();
            var waits=new List<double>();
            double low=0, below20=0, saturated=0, sampled=0;
            foreach (var row in run.Rows) {
                double part=Math.Min(row.Start+row.Seconds,start+length)-Math.Max(start,row.Start);
                if (part<=0) continue;
                double fps=row.Frames/row.Seconds;
                frames+=part*fps;
                seconds+=part;
                if (fps>=29) near+=part;
                if (fps<16) low+=part;
                if (fps<20) below20+=part;
                if (row.Wait>=0) waits.Add(row.Wait);
                if (row.Busy>=0) {
                    sampled+=part;
                    if(row.Busy>=95) saturated+=part;
                }
                p99.Add(row.P99);
                if(row.Over.HasValue) pressure.Add(row.Over.Value);
                if(row.ProgramMs>=0) target.Add(row.ProgramMs);
                if (row.Light>=0) {
                    lights.Add(row.Light);
                    litSeconds+=part;
                    litFrames+=part*fps;
                }
            }
            if (seconds<=0) throw new InvalidDataException("Trecho fora do log.");
            string report=string.Format("{0}\n{1:F2} FPS   |   {2:F1}% do tempo a 29 FPS ou mais\nMediana dos p99 por janela: {3:F1} ms",run.Name,frames/seconds,100*near/seconds,Median(p99));
            report+=string.Format("\n{0:F1}% do tempo abaixo de 16 FPS   |   {1:F1} s",100*low/seconds,low);
            if(sampled>0 && waits.Count>0) report+=string.Format("\nEspera da GPU {0:F1} ms   |   GPU ≥95% por {1:F1}% do tempo medido",Median(waits),100*saturated/sampled);
            if(lights.Count>0) report+=string.Format("\nCom iluminação ({0}/{1} janelas): {2:F2} FPS   |   luz {3:F2} ms (mediana)",lights.Count,p99.Count,litFrames/litSeconds,Median(lights));
            else report+="\nSem dados de iluminação nesse trecho.";
            if(target.Count>0) report+=string.Format("\nShader 39f0…  {0:F2} ms em {1} janelas (já incluído na iluminação)",Median(target),target.Count);
            if(pressure.Count>0) report+=string.Format("\nVRAM menos orçamento (mediana): {0:+0;-0;0} MiB",Median(pressure));
            report+=string.Format("\n{0:F1}% do tempo em janelas abaixo de 20 FPS",100*below20/seconds);
            if(run.Held.HasValue) report+=string.Format("\nVRAM reservada, último registro do log inteiro = {0:F0} MiB",run.Held.Value);
            if(run.Refused>0) report+="\nPedidos de reserva recusados no log inteiro = "+run.Refused;
            if(run.Estimated) report+="\nDuração estimada pelos FPS arredondados do log.";
            return report + Edges(run,start,length);
        }

        internal static string Compare(string a, string b, int fromA, int fromB, int duration)
        {
            return CompareRange(a,b,fromA,fromB,duration,false);
        }

        static void FilterWorld(Run run)
        {
            run.Rows.RemoveAll(row => row.Draws<1000);
            if(run.Rows.Count==0) throw new InvalidDataException("Sem trechos de jogo identificados em "+run.Name+". Desmarque o filtro para ver o log completo.");
            run.Duration=0;
            foreach(var row in run.Rows) {
                row.Start=run.Duration;
                run.Duration+=row.Seconds;
            }
        }

        internal static string CompareRange(string a,string b,int fromA,int fromB,int duration,bool world)
        {
            Run first=Read(a), second=Read(b);
            if(world) { FilterWorld(first); FilterWorld(second); }
            double length=Math.Min(first.Duration-fromA,second.Duration-fromB);
            if(duration>0) length=Math.Min(duration,length);
            if(length<=0 || fromA<0 || fromB<0) throw new InvalidDataException("Início fora do período registrado.");
            return string.Format("Trechos de {0:F1} s, começando em {1} s e {2} s.\n\n",length,fromA,fromB)
                +Summary(first,fromA,length)+"\n\n"+Summary(second,fromB,length)
                +(first.Options!=second.Options ? "\n\nAtenção: os parâmetros registrados diferem." : "")
                +(world ? "\n\nFiltro de jogo estimado por ≥1.000 chamadas por quadro." : "\n\nInclui menus.")
                +"\nAs bordas usam a média da janela. Compare o mesmo trajeto.";
        }

        public static void Show(Form owner,string logs)
        {
            using (var pick=new OpenFileDialog {InitialDirectory=logs, Multiselect=true, Filter="Partidas|*jogo.log|Logs|*.log", Title="Escolha dois logs para comparar"}) {
                if(pick.ShowDialog(owner)!=DialogResult.OK) return;
                string[] files=pick.FileNames;
                if(files.Length!=2){MessageBox.Show(owner,"Selecione dois logs com Ctrl.","Comparar partidas");return;}
                using (var dialog=new Form {Text="Comparar partidas",Width=580,Height=312,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}) {
                    NumericUpDown[] fields=new NumericUpDown[3];
                    string[] labels={"Início A (s)   "+Path.GetFileName(files[0]),"Início B (s)   "+Path.GetFileName(files[1]),"Duração em segundos (0 usa todo o período comum)"};
                    for(int i=0;i<3;i++) {
                        fields[i]=new NumericUpDown {Left=448,Top=14+36*i,Width=86,Maximum=999999};
                        dialog.Controls.Add(fields[i]);
                        dialog.Controls.Add(new Label {Left=16,Top=17+36*i,Width=428,Text=labels[i]});
                    }
                    var onlyPlay=new CheckBox {Left=16,Top=126,AutoSize=true,Checked=true,Text="Só trechos de jogo (estimativa sem menus e preparação)"};
                    dialog.Controls.Add(onlyPlay);
                    var go=new Button {Text="Comparar",Left=396,Top=212,Width=137,Height=34};
                    dialog.Controls.Add(new Label {Left=16,Top=156,Width=525,Height=52,Text="Com o filtro, o início conta só o tempo de jogo. Para comparar a iluminação, marque a medição por etapa nas duas partidas."});
                    dialog.Controls.Add(go);
                    go.Click+=delegate {
                        go.Enabled=false;
                        bool filtered=onlyPlay.Checked;
                        int x=(int)fields[0].Value, y=(int)fields[1].Value, n=(int)fields[2].Value;
                        var worker=new Thread(delegate() {
                            string result;
                            try {result=CompareRange(files[0],files[1],x,y,n,filtered);}
                            catch(Exception ex){result=ex.Message;}
                            try {dialog.BeginInvoke((MethodInvoker)delegate {
                                go.Enabled=true;
                                using(var report = new Form {Text="Comparação de partidas",Width=790,
                                    Height=Math.Min(790,Screen.FromControl(dialog).WorkingArea.Height-30),
                                    StartPosition=FormStartPosition.CenterParent}) {
                                    var output = new TextBox {Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,
                                        ScrollBars=ScrollBars.Vertical,WordWrap=true,Font=dialog.Font,
                                        Text=result.Replace("\r\n","\n").Replace("\n",Environment.NewLine)};
                                    report.Controls.Add(output);
                                    report.Shown += delegate { output.Select(0,0); output.ScrollToCaret(); };
                                    report.ShowDialog(dialog);
                                }
                            });} catch(InvalidOperationException) { }
                        });
                        worker.IsBackground=true;
                        worker.Start();
                    };
                    dialog.ShowDialog(owner);
                }
            }
        }
    }
}

