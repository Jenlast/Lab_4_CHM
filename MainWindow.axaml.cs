using Avalonia.Controls;
using Avalonia.Interactivity;
using ScottPlot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Lab_4_CHM;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void Calculate_Click(object sender, RoutedEventArgs e)
    {
        BuildPlots();
    }

    private void BuildPlots()
    {
        ErrorTextBlock.Text = "";
        OutputLog.Text = ""; 
        
        try
        {
            List<double> xPoints = new List<double>();
            List<double> yPoints = new List<double>();
            
            string rawText = InputCoordinates.Text ?? "";
            string[] lines = rawText.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                string[] parts = line.Trim().Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2)
                {
                    xPoints.Add(double.Parse(parts[0].Replace('.', ',')));
                    yPoints.Add(double.Parse(parts[1].Replace('.', ',')));
                }
            }

            if (xPoints.Count < 3) throw new Exception("Мінімум 3 точки потрібно для побудови сплайну!");

            var sortedPoints = xPoints.Zip(yPoints, (x, y) => new { X = x, Y = y }).OrderBy(p => p.X).ToList();
            double[] X = sortedPoints.Select(p => p.X).ToArray();
            double[] Y = sortedPoints.Select(p => p.Y).ToArray();

            // Створення сплайну та виведення результатів
            NaturalCubicSpline spline = new NaturalCubicSpline(X, Y);
            OutputLog.Text = spline.CalculationLog;

            double step = 0.2;
            double minX = X.Min();
            double maxX = X.Max();
            int stepsCount = (int)Math.Ceiling((maxX - minX) / step);

            double[] xFunc = new double[stepsCount + 1];
            double[] yLagrange = new double[stepsCount + 1];
            double[] ySpline = new double[stepsCount + 1];
            double[] yDiff = new double[stepsCount + 1];

            for (int i = 0; i <= stepsCount; i++)
            {
                double x = minX + i * step;
                if (x > maxX) x = maxX;

                xFunc[i] = x;
                yLagrange[i] = Lagrange(x, X, Y);
                ySpline[i] = spline.Interpolate(x);
                yDiff[i] = Math.Abs(yLagrange[i] - ySpline[i]);
            }

            // Графіки
            PlotFunctions.Plot.Clear();
            var lagLine = PlotFunctions.Plot.Add.Scatter(xFunc, yLagrange);
            lagLine.LegendText = "Поліном Лагранжа";
            lagLine.Color = ScottPlot.Colors.Blue;
            lagLine.LineWidth = 2;
            lagLine.MarkerSize = 0;

            var splLine = PlotFunctions.Plot.Add.Scatter(xFunc, ySpline);
            splLine.LegendText = "Кубічний сплайн";
            splLine.Color = ScottPlot.Colors.Green;
            splLine.LineWidth = 2;
            splLine.MarkerSize = 0;

            var pts = PlotFunctions.Plot.Add.Scatter(X, Y);
            pts.LegendText = "Вузлові точки";
            pts.Color = ScottPlot.Colors.Black;
            pts.LineWidth = 0; 
            pts.MarkerSize = 8; 

            PlotFunctions.Plot.Title("Інтерполяція: Лагранж та Сплайн");
            PlotFunctions.Plot.ShowLegend();
            PlotFunctions.Refresh();

            PlotDifference.Plot.Clear();
            var diffLine = PlotDifference.Plot.Add.Scatter(xFunc, yDiff);
            diffLine.LegendText = "Різниця |Лагранж - Сплайн|";
            diffLine.Color = ScottPlot.Colors.Red;
            diffLine.LineWidth = 2;
            diffLine.MarkerSize = 0;

            PlotDifference.Plot.Title("Функція похибки у вузлових та невузлових точках");
            PlotDifference.Plot.ShowLegend();
            PlotDifference.Refresh();
        }
        catch (Exception ex)
        {
            ErrorTextBlock.Text = "Помилка: " + ex.Message;
        }
    }

    private double Lagrange(double x, double[] X, double[] Y)
    {
        double sum = 0;
        for (int i = 0; i < X.Length; i++)
        {
            double p = 1;
            for (int j = 0; j < X.Length; j++)
            {
                if (i != j) p *= (x - X[j]) / (X[i] - X[j]);
            }
            sum += Y[i] * p;
        }
        return sum;
    }
}

public class NaturalCubicSpline
{
    private double[] x, y, m; 
    public string CalculationLog { get; private set; }

    public NaturalCubicSpline(double[] X, double[] Y)
    {
        int n = X.Length;
        x = X;
        y = Y;
        m = new double[n];
        
        StringBuilder log = new StringBuilder();

        // 1. Обчислення h
        double[] h = new double[n - 1];
        for (int i = 0; i < n - 1; i++) {
            h[i] = x[i + 1] - x[i];
            log.AppendLine($"h{i} = x{i+1} - x{i} = {h[i]:F2}");
        }
        log.AppendLine();

        // 2. Обчислення d
        double[] d = new double[n - 1];
        for (int i = 0; i < n - 1; i++) {
            d[i] = (y[i + 1] - y[i]) / h[i];
            log.AppendLine($"d{i} = (y{i+1} - y{i}) / h{i} = {d[i]:F3}");
        }
        log.AppendLine();

        // 3. Обчислення u (вектор правої частини)
        double[] u = new double[n - 2];
        for (int i = 1; i < n - 1; i++) {
            u[i - 1] = 6 * (d[i] - d[i - 1]);
            log.AppendLine($"u{i} = 6(d{i} - d{i-1}) = {u[i-1]:F3}");
        }
        log.AppendLine();

        // 4. Формування матриці: масиви A (під діагоналлю), B (діагональ), C (над діагоналлю)
        double[] A = new double[n - 2]; 
        double[] B = new double[n - 2]; 
        double[] C = new double[n - 2]; 

        for (int i = 1; i < n - 1; i++) {
            A[i - 1] = h[i - 1];
            B[i - 1] = 2 * (h[i - 1] + h[i]);
            C[i - 1] = h[i];
        }

        // --- ВІЗУАЛІЗАЦІЯ СИСТЕМИ РІВНЯНЬ ---
        for (int i = 1; i < n - 1; i++) {
            log.AppendLine($"h{i-1}m{i-1} + 2(h{i-1}+h{i})m{i} + h{i}m{i+1} = u{i}");
        }
        log.AppendLine("\n        ↓ (застосовуємо m0 = 0, mn = 0)");

        for (int i = 1; i < n - 1; i++) {
            string term1 = (i == 1) ? "0" : $"h{i-1}m{i-1}";
            string term3 = (i == n - 2) ? "0" : $"h{i}m{i+1}";
            log.AppendLine($"{term1} + 2(h{i-1}+h{i})m{i} + {term3} = u{i}");
        }
        log.AppendLine("\n        ↓ (Матричний вигляд з формулами)");

        // --- ВІЗУАЛІЗАЦІЯ: МАТРИЦЯ (ФОРМУЛИ) ---
        for (int i = 1; i < n - 1; i++) {
            string row = "| ";
            for (int j = 1; j < n - 1; j++) {
                if (i == j) row += $"2(h{i-1}+h{i})".PadRight(12);
                else if (j == i - 1) row += $"h{i-1}".PadRight(12);
                else if (j == i + 1) row += $"h{i}".PadRight(12);
                else row += "0".PadRight(12);
            }
            row += $" | * | m{i} | = | u{i} |";
            log.AppendLine(row);
        }
        log.AppendLine("\n        ↓ (Матричний вигляд з числами)");

        // --- ВІЗУАЛІЗАЦІЯ: МАТРИЦЯ (ЧИСЛА) ---
        for (int i = 0; i < n - 2; i++) {
            string row = "| ";
            for (int j = 0; j < n - 2; j++) {
                if (i == j) row += $"{B[i],6:F2} ";
                else if (j == i - 1) row += $"{A[i],6:F2} ";
                else if (j == i + 1) row += $"{C[i],6:F2} ";
                else row += $"{"0",6} ";
            }
            row += $" | * | m{i+1} | = | {u[i],6:F2} |";
            log.AppendLine(row);
        }

        // --- РОЗВ'ЯЗАННЯ МЕТОДОМ ПРОГОНКИ ---
        double[] cp = new double[n - 2];
        double[] dp = new double[n - 2];

        if (n > 2)
        {
            cp[0] = C[0] / B[0];
            dp[0] = u[0] / B[0];

            for (int i = 1; i < n - 2; i++)
            {
                double denom = B[i] - A[i] * cp[i - 1];
                cp[i] = C[i] / denom;
                dp[i] = (u[i] - A[i] * dp[i - 1]) / denom;
            }

            m[n - 2] = dp[n - 3];
            for (int i = n - 3; i > 0; i--)
            {
                m[i] = dp[i - 1] - cp[i - 1] * m[i + 1];
            }
        }
        
        m[0] = 0;
        m[n - 1] = 0;

        log.AppendLine("\n        ↓ (Отриманий вектор других похідних)");
        for (int i = 0; i < n; i++)
        {
            log.AppendLine($"m{i} = {m[i]:F4}");
        }

        // ==========================================
        // ДОДАНА ПЕРЕВІРКА: Матриця * Вектор m == u
        // ==========================================
        log.AppendLine("\n--- ПЕРЕВІРКА ---");
        log.AppendLine("Множимо матрицю на вектор m і порівнюємо з вектором u:");
        
        for (int i = 0; i < n - 2; i++)
        {
            // Формула множення рядка тридіагональної матриці на вектор m.
            // Оскільки m[0] = 0 і m[n-1] = 0, ця формула працює без виходу за межі масиву
            double calculatedU = A[i] * m[i] + B[i] * m[i + 1] + C[i] * m[i + 2];
            double originalU = u[i];

            // Порівнюємо значення з допуском на машинну похибку (1e-6)
            bool isCorrect = Math.Abs(calculatedU - originalU) < 1e-6;
            string status = isCorrect ? "ОК" : "ПОМИЛКА";

            log.AppendLine($"Рядок {i + 1}: Розраховано = {calculatedU,7:F4} | Оригінал u{i+1} = {originalU,7:F4}  [{status}]");
        }

        CalculationLog = log.ToString();
    }

    public double Interpolate(double xi)
    {
        int n = x.Length;
        int k = 0;
        for (int i = 0; i < n - 1; i++) {
            if (xi >= x[i] && xi <= x[i + 1]) { k = i; break; }
        }
        if (xi < x[0]) k = 0;
        if (xi > x[n - 1]) k = n - 2;

        double hk = x[k + 1] - x[k];
        double term1 = m[k] / (6 * hk) * Math.Pow(x[k + 1] - xi, 3);
        double term2 = m[k + 1] / (6 * hk) * Math.Pow(xi - x[k], 3);
        double term3 = (y[k] / hk - m[k] * hk / 6) * (x[k + 1] - xi);
        double term4 = (y[k + 1] / hk - m[k + 1] * hk / 6) * (xi - x[k]);

        return term1 + term2 + term3 + term4;
    }
}