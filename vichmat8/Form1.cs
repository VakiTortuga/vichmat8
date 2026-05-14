using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace vichmat8
{
    public static class DifferentialEquation
    {
        public static double F(double x, double y) => 10 - 2 * y - x;
        public static double ExactSolution(double x) => (21.0 - 2.0 * x) / 4.0 - (11.0 / 4.0) * Math.Exp(10 - 2 * x);
    }

    public static class Solvers
    {
        public static (double[] x, double[] y) Euler(double x0, double y0, double xn, double h)
        {
            int steps = (int)Math.Ceiling((xn - x0) / h);
            double[] x = new double[steps + 1], y = new double[steps + 1];
            x[0] = x0; y[0] = y0;
            for (int i = 0; i < steps; i++)
            {
                x[i + 1] = Math.Min(x[i] + h, xn);
                double ah = x[i + 1] - x[i];
                y[i + 1] = y[i] + ah * DifferentialEquation.F(x[i], y[i]);
            }
            return (x, y);
        }

        public static (double[] x, double[] y) ImprovedEuler(double x0, double y0, double xn, double h)
        {
            int steps = (int)Math.Ceiling((xn - x0) / h);
            double[] x = new double[steps + 1], y = new double[steps + 1];
            x[0] = x0; y[0] = y0;
            for (int i = 0; i < steps; i++)
            {
                x[i + 1] = Math.Min(x[i] + h, xn);
                double ah = x[i + 1] - x[i];
                double f1 = DifferentialEquation.F(x[i], y[i]);
                double f2 = DifferentialEquation.F(x[i + 1], y[i] + ah * f1);
                y[i + 1] = y[i] + ah * (f1 + f2) / 2.0;
            }
            return (x, y);
        }

        public static (double[] x, double[] y, int evals) RungeKuttaMerson(double x0, double y0, double xn, double hStart, double eps)
        {
            var xl = new List<double>(); var yl = new List<double>();
            double x = x0, y = y0, h = hStart;
            int evals = 0;
            xl.Add(x); yl.Add(y);
            while (x < xn - 1e-12)
            {
                if (x + h > xn) h = xn - x;
                bool ok = false;
                while (!ok)
                {
                    double k1 = h * DifferentialEquation.F(x, y);
                    double k2 = h * DifferentialEquation.F(x + h / 3, y + k1 / 3);
                    double k3 = h * DifferentialEquation.F(x + h / 3, y + k1 / 6 + k2 / 6);
                    double k4 = h * DifferentialEquation.F(x + h / 2, y + k1 / 8 + 3 * k3 / 8);
                    double k5 = h * DifferentialEquation.F(x + h, y + k1 / 2 - 3 * k3 / 2 + 2 * k4);
                    evals += 5;
                    double delta = Math.Abs(2 * k1 - 9 * k3 + 8 * k4 - k5) / 30;
                    if (delta >= eps) h /= 2;
                    else
                    {
                        y += k1 / 6 + 2 * k4 / 3 + k5 / 6;
                        x += h; ok = true;
                        if (delta <= eps / 32) h *= 2;
                    }
                }
                xl.Add(x); yl.Add(y);
            }
            return (xl.ToArray(), yl.ToArray(), evals);
        }

        public static (double[] x, double[] y) Adams5(double x0, double y0, double xn, double h)
        {
            int steps = (int)Math.Ceiling((xn - x0) / h);
            double[] x = new double[steps + 1], y = new double[steps + 1];
            x[0] = x0; y[0] = y0;
            for (int i = 0; i < 4 && i < steps; i++)
            {
                double xi = x[i], yi = y[i];
                double ah = Math.Min(h, xn - xi);
                double k1 = DifferentialEquation.F(xi, yi);
                double k2 = DifferentialEquation.F(xi + ah / 2, yi + ah * k1 / 2);
                double k3 = DifferentialEquation.F(xi + ah / 2, yi + ah * k2 / 2);
                double k4 = DifferentialEquation.F(xi + ah, yi + ah * k3);
                x[i + 1] = xi + ah;
                y[i + 1] = yi + ah * (k1 + 2 * k2 + 2 * k3 + k4) / 6;
            }
            double[] F = new double[5];
            for (int i = 0; i < 5 && i <= steps; i++)
                F[i] = DifferentialEquation.F(x[i], y[i]);
            for (int i = 4; i < steps; i++)
            {
                double ah = Math.Min(h, xn - x[i]);
                x[i + 1] = x[i] + ah;
                y[i + 1] = y[i] + ah / 720 * (1901 * F[4] - 2774 * F[3] + 2616 * F[2] - 1274 * F[1] + 251 * F[0]);
                for (int j = 0; j < 4; j++) F[j] = F[j + 1];
                F[4] = DifferentialEquation.F(x[i + 1], y[i + 1]);
            }
            return (x, y);
        }
    }

    // Область графика с зумом колёсиком
    public class PlotBox : Panel
    {
        public double XMin = 5, XMax = 10, YMin = -0.5, YMax = 3.0;
        public double ViewXMin, ViewXMax, ViewYMin, ViewYMax;
        public string Title = "";
        public List<(double[] x, double[] y, Color color, float width, string label)> Curves = new();

        private Label titleLabel;

        public PlotBox()
        {
            ViewXMin = XMin; ViewXMax = XMax;
            ViewYMin = YMin; ViewYMax = YMax;

            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;

            titleLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Arial", 9, FontStyle.Bold),
                Location = new Point(8, 8),
                BackColor = Color.Transparent
            };
            Controls.Add(titleLabel);

            Paint += OnPaintPlot;
            MouseWheel += OnMouseWheel;
            MouseDoubleClick += (s, e) => { ResetView(); Invalidate(); };
        }

        private void OnMouseWheel(object sender, MouseEventArgs e)
        {
            // Зум к позиции курсора
            double mouseXRatio = (double)(e.X - 55) / (Width - 75);
            double mouseYRatio = (double)(e.Y - 10) / (Height - 65);

            mouseXRatio = Math.Clamp(mouseXRatio, 0, 1);
            mouseYRatio = Math.Clamp(mouseYRatio, 0, 1);

            double mouseX = ViewXMin + (ViewXMax - ViewXMin) * mouseXRatio;
            double mouseY = ViewYMin + (ViewYMax - ViewYMin) * (1 - mouseYRatio);

            double factor = e.Delta > 0 ? 0.8 : 1.25;
            double newDX = (ViewXMax - ViewXMin) * factor;
            double newDY = (ViewYMax - ViewYMin) * factor;

            ViewXMin = mouseX - newDX * mouseXRatio;
            ViewXMax = mouseX + newDX * (1 - mouseXRatio);
            ViewYMin = mouseY - newDY * (1 - mouseYRatio);
            ViewYMax = mouseY + newDY * mouseYRatio;

            // Ограничения
            ViewXMin = Math.Max(XMin - 1, ViewXMin);
            ViewXMax = Math.Min(XMax + 1, ViewXMax);
            ViewYMin = Math.Max(YMin - 5, ViewYMin);
            ViewYMax = Math.Min(YMax + 5, ViewYMax);

            Invalidate();
        }

        public void ResetView()
        {
            ViewXMin = XMin; ViewXMax = XMax;
            ViewYMin = YMin; ViewYMax = YMax;
        }

        public void AutoScaleY()
        {
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (var curve in Curves)
            {
                for (int i = 0; i < curve.x.Length; i++)
                {
                    if (curve.x[i] >= ViewXMin && curve.x[i] <= ViewXMax)
                    {
                        if (curve.y[i] < minY) minY = curve.y[i];
                        if (curve.y[i] > maxY) maxY = curve.y[i];
                    }
                }
            }
            if (minY < double.MaxValue)
            {
                double pad = (maxY - minY) * 0.2;
                if (pad < 0.1) pad = 0.3;
                YMin = minY - pad;
                YMax = maxY + pad;
                ViewYMin = YMin;
                ViewYMax = YMax;
            }
        }

        private void OnPaintPlot(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = Width, h = Height;
            int margin = 55;
            int plotW = w - margin - 20;
            int plotH = h - margin - 20;

            titleLabel.Text = Title;

            // Фон
            g.FillRectangle(Brushes.White, margin, 10, plotW, plotH);
            g.DrawRectangle(Pens.Black, margin, 10, plotW, plotH);

            // Сетка
            using (Pen gp = new Pen(Color.LightGray, 0.3f))
            {
                for (int i = 0; i <= 10; i++)
                {
                    int gx = margin + plotW * i / 10;
                    int gy = 10 + plotH * i / 10;
                    g.DrawLine(gp, gx, 10, gx, 10 + plotH);
                    g.DrawLine(gp, margin, gy, margin + plotW, gy);
                }
            }

            // Подписи осей
            using (Font af = new Font("Arial", 7))
            {
                for (int i = 0; i <= 10; i++)
                {
                    double xv = ViewXMin + (ViewXMax - ViewXMin) * i / 10;
                    double yv = ViewYMin + (ViewYMax - ViewYMin) * i / 10;
                    int gx = margin + plotW * i / 10;
                    int gy = 10 + plotH - plotH * i / 10;
                    g.DrawString($"{xv:F1}", af, Brushes.Black, gx - 8, 10 + plotH + 3);
                    g.DrawString($"{yv:F3}", af, Brushes.Black, 2, gy - 7);
                }
            }

            // Кривые
            foreach (var (x, y, color, width, _) in Curves)
            {
                if (x == null || x.Length < 2) continue;
                using (Pen pen = new Pen(color, width))
                {
                    PointF[] pts = new PointF[x.Length];
                    for (int i = 0; i < x.Length; i++)
                    {
                        float px = margin + (float)((x[i] - ViewXMin) / (ViewXMax - ViewXMin) * plotW);
                        float py = 10 + (float)((ViewYMax - y[i]) / (ViewYMax - ViewYMin) * plotH);
                        pts[i] = new PointF(px, py);
                    }
                    g.DrawLines(pen, pts);
                }
            }

            // Легенда
            int ly = 18;
            using (Font lf = new Font("Consolas", 7))
            {
                foreach (var (_, _, color, width, label) in Curves)
                {
                    using (Pen p = new Pen(color, width))
                        g.DrawLine(p, margin + plotW - 200, ly + 4, margin + plotW - 175, ly + 4);
                    g.DrawString(label, lf, Brushes.Black, margin + plotW - 170, ly);
                    ly += 16;
                }
            }
        }
    }

    public partial class Form1 : Form
    {
        private double x0 = 5, y0 = 0, xn = 10;
        private double eps = 1e-6;
        private double[] hValues = { 0.5, 0.25, 0.1, 0.05, 0.01 };
        private Color[] hColors = { Color.Red, Color.DodgerBlue, Color.Green, Color.Orange, Color.Purple };
        private string[] methodNames = { "Эйлер", "Испр. Эйлер", "Адамс-5", "Рунге-Кутты-Мерсон" };

        private PlotBox plotComparison;
        private PlotBox plotExperiment;
        private ComboBox methodCombo;
        private TextBox hInput;
        private RichTextBox infoBox;

        public Form1()
        {
            Text = "Задача Коши: y' = 10 - 2y - x,  y(5) = 0 | Колёсико — зум, двойной клик — сброс";
            Size = new Size(1200, 950);
            StartPosition = FormStartPosition.CenterScreen;

            InitializeComponents();
            UpdateAll();
        }

        private void InitializeComponents()
        {
            // Верхняя панель управления
            Panel topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 45,
                BackColor = Color.FromArgb(240, 240, 240)
            };

            Label lblH = new Label { Text = "Шаг h:", Location = new Point(15, 14), AutoSize = true, Font = new Font("Arial", 9) };
            hInput = new TextBox { Text = "0.1", Location = new Point(65, 12), Width = 60, Font = new Font("Arial", 9) };

            Label lblMethod = new Label { Text = "Метод для экспериментов:", Location = new Point(140, 14), AutoSize = true, Font = new Font("Arial", 9) };
            methodCombo = new ComboBox
            {
                Location = new Point(315, 12),
                Width = 180,
                Font = new Font("Arial", 9),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            methodCombo.Items.AddRange(new object[] { "Метод Эйлера", "Исправленный метод Эйлера", "Метод Адамса 5-го порядка", "Рунге-Кутты-Мерсон" });
            methodCombo.SelectedIndex = 0;
            methodCombo.SelectedIndexChanged += (s, e) => UpdateAll();

            hInput.TextChanged += (s, e) => UpdateAll();

            topPanel.Controls.AddRange(new Control[] { lblH, hInput, lblMethod, methodCombo });

            // Панель с графиками
            Panel graphsPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 500
            };

            plotComparison = new PlotBox
            {
                Location = new Point(10, 10),
                Size = new Size(1160, 235),
                Title = "Сравнение методов"
            };

            plotExperiment = new PlotBox
            {
                Location = new Point(10, 255),
                Size = new Size(1160, 235),
                Title = "Эксперименты с шагом"
            };

            graphsPanel.Controls.Add(plotComparison);
            graphsPanel.Controls.Add(plotExperiment);

            // Теоретические сведения
            infoBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 9),
                ReadOnly = true,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            Controls.Add(infoBox);
            Controls.Add(graphsPanel);
            Controls.Add(topPanel);
        }

        private void UpdateAll()
        {
            if (!double.TryParse(hInput.Text, out double h) || h <= 0)
                h = 0.1;

            double exactEnd = DifferentialEquation.ExactSolution(xn);
            var exact = GenerateExact();

            // ===== Верхний график: сравнение 4 методов =====
            plotComparison.Curves.Clear();
            plotComparison.Curves.Add((exact.x, exact.y, Color.Black, 2.5f, "Точное"));

            var eu = Solvers.Euler(x0, y0, xn, h);
            plotComparison.Curves.Add((eu.x, eu.y, Color.Red, 1.5f, $"Эйлер (ош.{Math.Abs(eu.y.Last() - exactEnd):E3})"));

            var ie = Solvers.ImprovedEuler(x0, y0, xn, h);
            plotComparison.Curves.Add((ie.x, ie.y, Color.DodgerBlue, 1.5f, $"Испр.Эйлер (ош.{Math.Abs(ie.y.Last() - exactEnd):E3})"));

            var ad = Solvers.Adams5(x0, y0, xn, h);
            plotComparison.Curves.Add((ad.x, ad.y, Color.Green, 1.5f, $"Адамс-5 (ош.{Math.Abs(ad.y.Last() - exactEnd):E3})"));

            var (rm, ry, evals) = Solvers.RungeKuttaMerson(x0, y0, xn, h, eps);
            plotComparison.Curves.Add((rm, ry, Color.Orange, 1.5f, $"РКМ ε=1e-6 (ош.{Math.Abs(ry.Last() - exactEnd):E3})"));

            plotComparison.AutoScaleY();
            plotComparison.ResetView();
            plotComparison.Invalidate();

            // ===== Нижний график: эксперименты =====
            plotExperiment.Curves.Clear();
            plotExperiment.Curves.Add((exact.x, exact.y, Color.Black, 2.5f, "Точное"));

            int methodIdx = methodCombo.SelectedIndex;

            if (methodIdx == 3) // РКМ — разные ε
            {
                double[] epsValues = { 1e-2, 1e-4, 1e-6, 1e-8 };
                Color[] epsColors = { Color.Red, Color.Green, Color.Blue, Color.Orange };
                for (int i = 0; i < epsValues.Length; i++)
                {
                    var (rx, ry2, ev) = Solvers.RungeKuttaMerson(x0, y0, xn, h, epsValues[i]);
                    plotExperiment.Curves.Add((rx, ry2, epsColors[i], 1.5f,
                        $"ε={epsValues[i]:0.0e+00} (ош.{Math.Abs(ry2.Last() - exactEnd):E3})"));
                }
            }
            else // Обычные методы — разные h
            {
                for (int i = 0; i < hValues.Length; i++)
                {
                    (double[] x, double[] y) res = methodIdx switch
                    {
                        0 => Solvers.Euler(x0, y0, xn, hValues[i]),
                        1 => Solvers.ImprovedEuler(x0, y0, xn, hValues[i]),
                        2 => Solvers.Adams5(x0, y0, xn, hValues[i]),
                        _ => Solvers.Euler(x0, y0, xn, hValues[i])
                    };
                    plotExperiment.Curves.Add((res.x, res.y, hColors[i], 1.5f,
                        $"h={hValues[i]} (ош.{Math.Abs(res.y.Last() - exactEnd):E3})"));
                }
            }

            plotExperiment.Title = $"Эксперименты: {methodNames[methodIdx]}";
            plotExperiment.AutoScaleY();
            plotExperiment.ResetView();
            plotExperiment.Invalidate();

            // ===== Теоретические сведения =====
            string theory = @"══════════════════════════════════════════════════════════
  ЗАДАЧА КОШИ: y' = 10 - 2y - x,  y(5) = 0
══════════════════════════════════════════════════════════

Точное решение: y(x) = (21-2x)/4 - (11/4)·e^(10-2x)

ТАБЛИЦА ПОГРЕШНОСТЕЙ В КОНЕЧНОЙ ТОЧКЕ x = 10
──────────────────────────────────────────────────────
   h         Эйлер        Испр.Эйлер      Адамс-5
──────────────────────────────────────────────────────
";

            foreach (double hv in hValues)
            {
                var e1 = Solvers.Euler(x0, y0, xn, hv);
                var e2 = Solvers.ImprovedEuler(x0, y0, xn, hv);
                var e3 = Solvers.Adams5(x0, y0, xn, hv);
                theory += $"{hv,7:F2}     {Math.Abs(e1.y.Last() - exactEnd),12:E6}   {Math.Abs(e2.y.Last() - exactEnd),12:E6}   {Math.Abs(e3.y.Last() - exactEnd),12:E6}\n";
            }

            var rkm = Solvers.RungeKuttaMerson(x0, y0, xn, h, eps);
            theory += $@"
──────────────────────────────────────────────────────

Рунге-Кутты-Мерсон (eps=1e-6):
  Точек: {rkm.x.Length}, вычислений f: {rkm.evals}
  Погрешность в x=10: {Math.Abs(rkm.y.Last() - exactEnd):E6}

УПРАВЛЕНИЕ ГРАФИКАМИ:
  • Колёсико мыши над графиком — зум
  • Двойной клик по графику — сброс зума
";

            infoBox.Text = theory;
        }

        private (double[] x, double[] y) GenerateExact()
        {
            int n = 500;
            double[] x = new double[n + 1];
            double[] y = new double[n + 1];
            for (int i = 0; i <= n; i++)
            {
                x[i] = x0 + (xn - x0) * i / n;
                y[i] = DifferentialEquation.ExactSolution(x[i]);
            }
            return (x, y);
        }
    }
}
