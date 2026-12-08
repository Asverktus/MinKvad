using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MinKvad.Calculations;
using MinKvad.Models;
using MinKvad.Import;
using ScottPlot.WinForms;


namespace MinKvad
{
  public partial class Form1 : Form
  {
    private DataGridView dataGridViewPoints = null!;
    private FormsPlot formsPlot = null!;

    private Label labelLinearResult = null!;
    private Label labelQuadraticResult = null!;

    private CheckBox checkBoxLinear = null!;
    private CheckBox checkBoxQuadratic = null!;

    private List<DataPoint> lastPoints = new();

    private ApproximationResult? linearResult;
    private ApproximationResult? quadraticResult;

    private bool hasCalculated;
    private bool isUpdatingData;

    public Form1()
    {
      InitializeComponent();

      InitializeWindow();
      InitializeMenu();
      InitializeInterface();
      InitializeEvents();
    }

    // Настройка главного окна.
    private void InitializeWindow()
    {
      Text = "MinKvad — Метод наименьших квадратов";

      StartPosition = FormStartPosition.CenterScreen;
      Size = new Size(1250, 800);
      MinimumSize = new Size(950, 650);

      Font = new Font("Segoe UI", 10);
    }

    // Создание меню.
    private void InitializeMenu()
    {
      MenuStrip menuStrip = new MenuStrip();

      ToolStripMenuItem fileMenu = new ToolStripMenuItem("Файл");
      ToolStripMenuItem dataMenu = new ToolStripMenuItem("Данные");
      ToolStripMenuItem aboutMenu = new ToolStripMenuItem("О программе");

      ToolStripMenuItem excelItem =
          new ToolStripMenuItem("Загрузить из Excel");

      ToolStripMenuItem googleItem =
          new ToolStripMenuItem("Загрузить из Google Таблиц");

      ToolStripMenuItem exitItem =
          new ToolStripMenuItem("Выход");

      ToolStripMenuItem generateItem =
          new ToolStripMenuItem("Сгенерировать случайные точки");

      ToolStripMenuItem aboutItem =
          new ToolStripMenuItem("О программе");

      excelItem.Click +=
          (sender, e) => LoadExcelData();

      googleItem.Click +=
          async (sender, e) => await LoadGoogleSheetsDataAsync();

      exitItem.Click +=
          (sender, e) => Close();

      generateItem.Click +=
          (sender, e) => GenerateRandomData();

      aboutItem.Click +=
          (sender, e) => ShowAboutWindow();

      fileMenu.DropDownItems.Add(excelItem);
      fileMenu.DropDownItems.Add(googleItem);
      fileMenu.DropDownItems.Add(new ToolStripSeparator());
      fileMenu.DropDownItems.Add(exitItem);

      dataMenu.DropDownItems.Add(generateItem);

      aboutMenu.DropDownItems.Add(aboutItem);

      menuStrip.Items.Add(fileMenu);
      menuStrip.Items.Add(dataMenu);
      menuStrip.Items.Add(aboutMenu);

      MainMenuStrip = menuStrip;
      Controls.Add(menuStrip);
    }

    private void LoadExcelData()
    {
      using OpenFileDialog dialog = new OpenFileDialog
      {
        Title = "Выберите Excel-файл",
        Filter = "Файлы Excel (*.xlsx)|*.xlsx",
        FilterIndex = 1,
        Multiselect = false
      };

      if (dialog.ShowDialog(this) != DialogResult.OK)
        return;

      try
      {
        if (!dataGridViewPoints.EndEdit())
          return;

        List<DataPoint> importedPoints =
            DataImportService.LoadExcel(dialog.FileName);

        if (importedPoints.Count == 0)
        {
          MessageBox.Show(
              "В файле не найдено подходящих числовых данных.",
              "Импорт Excel",
              MessageBoxButtons.OK,
              MessageBoxIcon.Information);

          return;
        }

        AppendImportedPoints(importedPoints);

        MessageBox.Show(
            $"Успешно загружено точек: {importedPoints.Count}.",
            "Импорт Excel",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
      }
      catch (Exception ex)
      {
        MessageBox.Show(
            "Не удалось загрузить Excel-файл.\n\n" + ex.Message,
            "Ошибка импорта",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
      }
    }

    private async Task LoadGoogleSheetsDataAsync()
    {
      string? url = PromptForGoogleSheetsUrl();

      if (string.IsNullOrWhiteSpace(url))
        return;

      try
      {
        if (!dataGridViewPoints.EndEdit())
          return;

        List<DataPoint> importedPoints =
            await DataImportService.LoadGoogleSheetsAsync(url);

        if (importedPoints.Count == 0)
        {
          MessageBox.Show(
              "В Google Таблице не найдено подходящих числовых данных.",
              "Импорт Google Таблиц",
              MessageBoxButtons.OK,
              MessageBoxIcon.Information);

          return;
        }

        AppendImportedPoints(importedPoints);

        MessageBox.Show(
            $"Успешно загружено точек: {importedPoints.Count}.",
            "Импорт Google Таблиц",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
      }
      catch (Exception ex)
      {
        MessageBox.Show(
            "Не удалось загрузить данные из Google Таблиц.\n\n" +
            ex.Message,
            "Ошибка импорта",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
      }
    }

    private string? PromptForGoogleSheetsUrl()
    {
      using Form prompt = new Form
      {
        Text = "Загрузка из Google Таблиц",
        StartPosition = FormStartPosition.CenterParent,
        Size = new Size(520, 190),
        MinimumSize = new Size(480, 190),
        FormBorderStyle = FormBorderStyle.FixedDialog,
        MaximizeBox = false,
        MinimizeBox = false,
        ShowInTaskbar = false,
        Font = new Font("Segoe UI", 10)
      };

      Label instructionLabel = new Label
      {
        Text = "Вставьте ссылку на Google Таблицу:",
        Location = new Point(15, 15),
        AutoSize = true
      };

      TextBox urlTextBox = new TextBox
      {
        Location = new Point(15, 45),
        Width = 475,
        Anchor = AnchorStyles.Top |
                   AnchorStyles.Left |
                   AnchorStyles.Right
      };

      Button loadButton = new Button
      {
        Text = "Загрузить",
        Width = 110,
        Height = 32,
        DialogResult = DialogResult.OK,
        Location = new Point(260, 95),
        Anchor = AnchorStyles.Right | AnchorStyles.Top
      };

      Button cancelButton = new Button
      {
        Text = "Отмена",
        Width = 110,
        Height = 32,
        DialogResult = DialogResult.Cancel,
        Location = new Point(380, 95),
        Anchor = AnchorStyles.Right | AnchorStyles.Top
      };

      prompt.Controls.Add(instructionLabel);
      prompt.Controls.Add(urlTextBox);
      prompt.Controls.Add(loadButton);
      prompt.Controls.Add(cancelButton);

      prompt.AcceptButton = loadButton;
      prompt.CancelButton = cancelButton;

      urlTextBox.Focus();

      if (prompt.ShowDialog(this) != DialogResult.OK)
        return null;

      return urlTextBox.Text.Trim();
    }

    private void AppendImportedPoints(List<DataPoint> importedPoints)
    {
      if (importedPoints == null || importedPoints.Count == 0)
        return;

      isUpdatingData = true;

      try
      {
        int lastFilledRow = -1;

        // Находим последнюю строку, в которой есть хотя бы одно значение.
        for (int i = 0; i < dataGridViewPoints.Rows.Count; i++)
        {
          DataGridViewRow row = dataGridViewPoints.Rows[i];

          if (row.IsNewRow)
            continue;

          bool hasX = !string.IsNullOrWhiteSpace(
              Convert.ToString(row.Cells["ColumnX"].Value));

          bool hasY = !string.IsNullOrWhiteSpace(
              Convert.ToString(row.Cells["ColumnY"].Value));

          if (hasX || hasY)
            lastFilledRow = i;
        }

        // Импортируем после последней заполненной строки.
        int insertIndex = lastFilledRow + 1;

        foreach (DataPoint point in importedPoints)
        {
          dataGridViewPoints.Rows.Insert(
              insertIndex,
              point.X.ToString(CultureInfo.CurrentCulture),
              point.Y.ToString(CultureInfo.CurrentCulture));

          insertIndex++;
        }
      }
      finally
      {
        isUpdatingData = false;
      }

      // Старые результаты больше не соответствуют новым данным.
      InvalidateCalculation();
    }

    private void ShowAboutWindow()
    {
      using Form aboutForm = new Form
      {
        Text = "О программе",
        StartPosition = FormStartPosition.CenterParent,
        Size = new Size(550, 470),
        MinimumSize = new Size(500, 420),
        FormBorderStyle = FormBorderStyle.FixedDialog,
        MaximizeBox = false,
        MinimizeBox = false,
        ShowInTaskbar = false,
        Font = new Font("Segoe UI", 10)
      };

      Label titleLabel = new Label
      {
        Text = "MinKvad",
        Dock = DockStyle.Top,
        Height = 55,
        Font = new Font("Segoe UI", 20, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleCenter
      };

      Label descriptionLabel = new Label
      {
        Text =
              "Программа для аппроксимации экспериментальных " +
              "данных методом наименьших квадратов.\n\n" +

              "НАЗНАЧЕНИЕ\n" +
              "Вычисление коэффициентов аппроксимирующих " +
              "полиномов по заданному набору точек.\n\n" +

              "МАТЕМАТИЧЕСКИЕ МОДЕЛИ\n" +
              "• Прямая первой степени: f(x) = a₀ + a₁x\n" +
              "• Парабола второй степени: f(x) = a₀ + a₁x + a₂x²\n\n" +

              "МЕТОД РАСЧЁТА\n" +
              "Формирование нормальной системы уравнений " +
              "метода наименьших квадратов и её решение " +
              "методом Гаусса.\n\n" +

              "ВОЗМОЖНОСТИ\n" +
              "• Ручной ввод исходных точек.\n" +
              "• Генерация тестовых данных.\n" +
              "• Построение графиков обеих аппроксимаций.\n" +
              "• Вывод коэффициентов и суммы квадратов ошибок.\n\n" +

              "Программа разработана на C# с использованием Windows Forms.",
        Dock = DockStyle.Fill,
        Padding = new Padding(20, 10, 20, 10),
        TextAlign = ContentAlignment.TopLeft
      };

      Button closeButton = new Button
      {
        Text = "Закрыть",
        Width = 110,
        Height = 35,
        DialogResult = DialogResult.OK,
        Anchor = AnchorStyles.Right | AnchorStyles.Bottom
      };

      Panel bottomPanel = new Panel
      {
        Dock = DockStyle.Bottom,
        Height = 55,
        Padding = new Padding(10)
      };

      closeButton.Location = new Point(
          bottomPanel.Width - closeButton.Width - 15,
          10);

      closeButton.Anchor =
          AnchorStyles.Right | AnchorStyles.Top;

      bottomPanel.Controls.Add(closeButton);

      aboutForm.Controls.Add(descriptionLabel);
      aboutForm.Controls.Add(bottomPanel);
      aboutForm.Controls.Add(titleLabel);

      aboutForm.AcceptButton = closeButton;

      aboutForm.ShowDialog(this);
    }

    // Создание основного интерфейса.
    private void InitializeInterface()
    {
      TableLayoutPanel mainLayout = new TableLayoutPanel
      {
        Dock = DockStyle.Fill,
        Padding = new Padding(10),
        ColumnCount = 2,
        RowCount = 1
      };

      mainLayout.ColumnStyles.Add(
          new ColumnStyle(SizeType.Percent, 35));

      mainLayout.ColumnStyles.Add(
          new ColumnStyle(SizeType.Percent, 65));

      // Левая часть — таблица точек.
      Panel leftPanel = new Panel
      {
        Dock = DockStyle.Fill,
        Padding = new Padding(5)
      };

      Label pointsTitle = new Label
      {
        Text = "Исходные точки",
        Dock = DockStyle.Top,
        Height = 35,
        Font = new Font("Segoe UI", 12, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft
      };

      dataGridViewPoints = new DataGridView
      {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = true,
        AllowUserToDeleteRows = true,
        AllowUserToResizeRows = false,
        AutoSizeColumnsMode =
              DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode =
              DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = true,
        RowHeadersWidth = 55,
        BackgroundColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle,
        EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2
      };

      dataGridViewPoints.Columns.Add(
          new DataGridViewTextBoxColumn
          {
            Name = "ColumnX",
            HeaderText = "X",
            SortMode = DataGridViewColumnSortMode.NotSortable
          });

      dataGridViewPoints.Columns.Add(
          new DataGridViewTextBoxColumn
          {
            Name = "ColumnY",
            HeaderText = "Y",
            SortMode = DataGridViewColumnSortMode.NotSortable
          });

      dataGridViewPoints.RowHeadersDefaultCellStyle.Alignment =
          DataGridViewContentAlignment.MiddleCenter;

      leftPanel.Controls.Add(dataGridViewPoints);
      leftPanel.Controls.Add(pointsTitle);

      // Правая часть — график и результаты.
      TableLayoutPanel rightLayout = new TableLayoutPanel
      {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 2,
        Padding = new Padding(5)
      };

      rightLayout.RowStyles.Add(
          new RowStyle(SizeType.Percent, 60));

      rightLayout.RowStyles.Add(
          new RowStyle(SizeType.Percent, 40));

      // Область графика.
      Panel graphPanel = new Panel
      {
        Dock = DockStyle.Fill
      };

      Label graphTitle = new Label
      {
        Text = "График аппроксимации",
        Dock = DockStyle.Top,
        Height = 35,
        Font = new Font("Segoe UI", 12, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft
      };

      FlowLayoutPanel graphOptions = new FlowLayoutPanel
      {
        Dock = DockStyle.Top,
        Height = 35,
        FlowDirection = FlowDirection.LeftToRight
      };

      checkBoxLinear = new CheckBox
      {
        Text = "Прямая (n = 1)",
        Checked = true,
        AutoSize = true,
        Margin = new Padding(5)
      };

      checkBoxQuadratic = new CheckBox
      {
        Text = "Парабола (n = 2)",
        Checked = true,
        AutoSize = true,
        Margin = new Padding(15, 5, 5, 5)
      };

      graphOptions.Controls.Add(checkBoxLinear);
      graphOptions.Controls.Add(checkBoxQuadratic);

      formsPlot = new FormsPlot
      {
        Dock = DockStyle.Fill
      };

      graphPanel.Controls.Add(formsPlot);
      graphPanel.Controls.Add(graphOptions);
      graphPanel.Controls.Add(graphTitle);

      // Область результатов.
      TableLayoutPanel resultsLayout = new TableLayoutPanel
      {
        Dock = DockStyle.Fill,
        ColumnCount = 2,
        RowCount = 1,
        Padding = new Padding(0, 10, 0, 0)
      };

      resultsLayout.ColumnStyles.Add(
          new ColumnStyle(SizeType.Percent, 50));

      resultsLayout.ColumnStyles.Add(
          new ColumnStyle(SizeType.Percent, 50));

      GroupBox linearGroup = new GroupBox
      {
        Text = "Результат: прямая",
        Dock = DockStyle.Fill,
        Padding = new Padding(8)
      };

      GroupBox quadraticGroup = new GroupBox
      {
        Text = "Результат: парабола",
        Dock = DockStyle.Fill,
        Padding = new Padding(8)
      };

      labelLinearResult = CreateResultLabel();
      labelQuadraticResult = CreateResultLabel();

      linearGroup.Controls.Add(labelLinearResult);
      quadraticGroup.Controls.Add(labelQuadraticResult);

      resultsLayout.Controls.Add(linearGroup, 0, 0);
      resultsLayout.Controls.Add(quadraticGroup, 1, 0);

      rightLayout.Controls.Add(graphPanel, 0, 0);
      rightLayout.Controls.Add(resultsLayout, 0, 1);

      mainLayout.Controls.Add(leftPanel, 0, 0);
      mainLayout.Controls.Add(rightLayout, 1, 0);

      // Нижняя панель кнопок.
      FlowLayoutPanel bottomPanel = new FlowLayoutPanel
      {
        Dock = DockStyle.Bottom,
        Height = 60,
        FlowDirection = FlowDirection.RightToLeft,
        Padding = new Padding(10),
        WrapContents = false
      };

      Button calculateButton = new Button
      {
        Text = "Рассчитать",
        Width = 140,
        Height = 35,
        BackColor = Color.LightGreen
      };

      Button clearButton = new Button
      {
        Text = "Очистить",
        Width = 120,
        Height = 35
      };

      calculateButton.Click +=
          (sender, e) => CalculateApproximation();

      clearButton.Click +=
          (sender, e) => ClearData();

      bottomPanel.Controls.Add(calculateButton);
      bottomPanel.Controls.Add(clearButton);

      Controls.Add(mainLayout);
      Controls.Add(bottomPanel);
    }

    // Создание подписей результатов.
    private Label CreateResultLabel()
    {
      return new Label
      {
        Dock = DockStyle.Fill,
        Text = "Ожидание расчёта...",
        TextAlign = ContentAlignment.TopLeft,
        Padding = new Padding(5),
        AutoSize = false,
        Font = new Font("Segoe UI", 9),
        AutoEllipsis = false
      };
    }

    // Подключение событий.
    private void InitializeEvents()
    {
      dataGridViewPoints.CellValueChanged +=
          DataGridViewPoints_CellValueChanged;

      dataGridViewPoints.CellValidating +=
          DataGridViewPoints_CellValidating;

      dataGridViewPoints.UserAddedRow +=
          DataGridViewPoints_UserAddedRow;

      dataGridViewPoints.RowsRemoved +=
          DataGridViewPoints_RowsRemoved;

      dataGridViewPoints.KeyDown +=
          DataGridViewPoints_KeyDown;

      checkBoxLinear.CheckedChanged +=
          (sender, e) => RedrawGraphIfCalculated();

      checkBoxQuadratic.CheckedChanged +=
          (sender, e) => RedrawGraphIfCalculated();
    }

    private void DataGridViewPoints_CellValueChanged(
        object? sender,
        DataGridViewCellEventArgs e)
    {
      if (!isUpdatingData)
        InvalidateCalculation();
    }

    private void DataGridViewPoints_UserAddedRow(
        object? sender,
        DataGridViewRowEventArgs e)
    {
      if (!isUpdatingData)
        InvalidateCalculation();
    }

    private void DataGridViewPoints_RowsRemoved(
        object? sender,
        DataGridViewRowsRemovedEventArgs e)
    {
      if (!isUpdatingData)
        InvalidateCalculation();
    }

    // Проверка ручного ввода чисел.
    private void DataGridViewPoints_CellValidating(
        object? sender,
        DataGridViewCellValidatingEventArgs e)
    {
      string value = Convert.ToString(
          e.FormattedValue,
          CultureInfo.CurrentCulture) ?? "";

      if (string.IsNullOrWhiteSpace(value))
        return;

      if (!TryParseNumber(value, out _))
      {
        e.Cancel = true;

        MessageBox.Show(
            "Введите корректное число.",
            "Ошибка ввода",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
      }
    }

    // Удаление целой строки клавишей Delete.
    private void DataGridViewPoints_KeyDown(
        object? sender,
        KeyEventArgs e)
    {
      if (e.KeyCode != Keys.Delete)
        return;

      if (dataGridViewPoints.CurrentRow == null ||
          dataGridViewPoints.CurrentRow.IsNewRow)
        return;

      List<DataGridViewRow> rowsToRemove =
          dataGridViewPoints.SelectedRows
              .Cast<DataGridViewRow>()
              .Where(row => !row.IsNewRow)
              .ToList();

      if (rowsToRemove.Count == 0)
        rowsToRemove.Add(dataGridViewPoints.CurrentRow);

      foreach (DataGridViewRow row in rowsToRemove)
      {
        if (!row.IsNewRow)
          dataGridViewPoints.Rows.Remove(row);
      }

      e.Handled = true;
      e.SuppressKeyPress = true;

      InvalidateCalculation();
    }

    // Преобразование строки в число.
    private bool TryParseNumber(string value, out double result)
    {
      return double.TryParse(
                 value,
                 NumberStyles.Float,
                 CultureInfo.CurrentCulture,
                 out result)
             ||
             double.TryParse(
                 value,
                 NumberStyles.Float,
                 CultureInfo.InvariantCulture,
                 out result);
    }

    // Получение исходных точек из таблицы.
    private List<DataPoint> ReadPointsFromTable()
    {
      List<DataPoint> points = new();

      foreach (DataGridViewRow row in dataGridViewPoints.Rows)
      {
        if (row.IsNewRow)
          continue;

        string xText = Convert.ToString(
            row.Cells["ColumnX"].Value,
            CultureInfo.CurrentCulture) ?? "";

        string yText = Convert.ToString(
            row.Cells["ColumnY"].Value,
            CultureInfo.CurrentCulture) ?? "";

        bool xEmpty = string.IsNullOrWhiteSpace(xText);
        bool yEmpty = string.IsNullOrWhiteSpace(yText);

        // Полностью пустая строка игнорируется.
        if (xEmpty && yEmpty)
          continue;

        double x = 0;
        double y = 0;

        // Пустая координата считается нулём.
        if (!xEmpty && !TryParseNumber(xText, out x))
          throw new ArgumentException(
              $"Некорректное значение X: {xText}");

        if (!yEmpty && !TryParseNumber(yText, out y))
          throw new ArgumentException(
              $"Некорректное значение Y: {yText}");

        points.Add(new DataPoint(x, y));
      }

      return points;
    }

    // Основной расчёт.
    private void CalculateApproximation()
    {
      if (!Validate())
        return;

      if (!dataGridViewPoints.EndEdit())
        return;

      try
      {
        lastPoints = ReadPointsFromTable();

        if (lastPoints.Count == 0)
        {
          MessageBox.Show(
              "Добавьте хотя бы одну точку.",
              "Нет данных",
              MessageBoxButtons.OK,
              MessageBoxIcon.Information);

          InvalidateCalculation();
          return;
        }

        // Рассчитываем прямую независимо от параболы.
        linearResult = null;

        try
        {
          linearResult = LeastSquaresCalculator.Calculate(
              lastPoints, 1);
        }
        catch (Exception ex)
        {
          labelLinearResult.Text =
              "Невозможно рассчитать прямую.\n\n" + ex.Message;
        }

        // Рассчитываем параболу независимо от прямой.
        quadraticResult = null;

        try
        {
          quadraticResult = LeastSquaresCalculator.Calculate(
              lastPoints, 2);
        }
        catch (Exception ex)
        {
          labelQuadraticResult.Text =
              "Невозможно рассчитать параболу.\n\n" + ex.Message;
        }

        if (linearResult != null)
        {
          labelLinearResult.Text =
              FormatResult(linearResult);
        }

        if (quadraticResult != null)
        {
          labelQuadraticResult.Text =
              FormatResult(quadraticResult);
        }

        hasCalculated = true;

        DrawGraph();
      }
      catch (Exception ex)
      {
        MessageBox.Show(
            ex.Message,
            "Ошибка расчёта",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);

        InvalidateCalculation();
      }
    }

    // Формирование текста с результатами.
    private string FormatResult(ApproximationResult result)
    {
      string equation = "f(x) = ";

      for (int i = 0; i < result.Coefficients.Length; i++)
      {
        double coefficient = result.Coefficients[i];

        string term = Math.Abs(coefficient).ToString(
            "0.#####",
            CultureInfo.CurrentCulture);

        if (i == 0)
        {
          equation += coefficient < 0
              ? "-" + term
              : term;
        }
        else
        {
          equation += coefficient < 0
              ? " - " + term
              : " + " + term;

          equation += i == 1
              ? "x"
              : "x²";
        }
      }

      string coefficients = string.Join(
          "\n",
          result.Coefficients.Select(
              (value, index) =>
                  $"a{index} = {value:G8}"));

      return equation +
             "\n\nКоэффициенты:\n" +
             coefficients +
             "\n\nСумма квадратов ошибок:\n" +
             result.SumSquaredErrors.ToString(
                 "G8",
                 CultureInfo.CurrentCulture);
    }

    // Построение графика.
    private void DrawGraph()
    {
      formsPlot.Plot.Clear();

      if (lastPoints.Count == 0)
      {
        formsPlot.Refresh();
        return;
      }

      // Исходные точки.
      double[] originalX = lastPoints.Select(p => p.X).ToArray();
      double[] originalY = lastPoints.Select(p => p.Y).ToArray();

      var originalScatter =
          formsPlot.Plot.Add.Scatter(originalX, originalY);

      originalScatter.LegendText = "Исходные точки";
      originalScatter.MarkerSize = 8;
      originalScatter.LineWidth = 0;

      double minX = lastPoints.Min(p => p.X);
      double maxX = lastPoints.Max(p => p.X);

      // Для построения кривых нужны различные значения X.
      if (minX != maxX)
      {
        const int sampleCount = 300;

        double[] curveX = new double[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
          curveX[i] = minX +
              (maxX - minX) * i / (sampleCount - 1);
        }

        // Прямая.
        if (linearResult != null && checkBoxLinear.Checked)
        {
          double[] curveY = curveX
              .Select(x => linearResult.Calculate(x))
              .ToArray();

          var linearPlot =
              formsPlot.Plot.Add.Scatter(curveX, curveY);

          linearPlot.LegendText = "Прямая (n = 1)";
          linearPlot.MarkerSize = 0;
          linearPlot.LineWidth = 2;
        }

        // Парабола.
        if (quadraticResult != null &&
            checkBoxQuadratic.Checked)
        {
          double[] curveY = curveX
              .Select(x => quadraticResult.Calculate(x))
              .ToArray();

          var quadraticPlot =
              formsPlot.Plot.Add.Scatter(curveX, curveY);

          quadraticPlot.LegendText = "Парабола (n = 2)";
          quadraticPlot.MarkerSize = 0;
          quadraticPlot.LineWidth = 2;
        }
      }

      formsPlot.Plot.XLabel("X");
      formsPlot.Plot.YLabel("Y");
      formsPlot.Plot.Title("Аппроксимация методом наименьших квадратов");

      formsPlot.Plot.ShowLegend();
      formsPlot.Plot.Axes.AutoScale();

      formsPlot.Refresh();
    }

    // Переключение графиков без повторного расчёта.
    private void RedrawGraphIfCalculated()
    {
      if (hasCalculated)
        DrawGraph();
    }

    // Сброс результатов после изменения данных.
    private void InvalidateCalculation()
    {
      if (isUpdatingData)
        return;

      linearResult = null;
      quadraticResult = null;

      lastPoints.Clear();

      hasCalculated = false;

      labelLinearResult.Text = "Ожидание расчёта...";
      labelQuadraticResult.Text = "Ожидание расчёта...";

      formsPlot.Plot.Clear();
      formsPlot.Refresh();
    }

    // Полная очистка таблицы.
    private void ClearData()
    {
      isUpdatingData = true;

      for (int i = dataGridViewPoints.Rows.Count - 1; i >= 0; i--)
      {
        if (!dataGridViewPoints.Rows[i].IsNewRow)
          dataGridViewPoints.Rows.RemoveAt(i);
      }

      isUpdatingData = false;

      InvalidateCalculation();
    }

    // Заполнение таблицы тестовым примером.
    private void GenerateRandomData()
    {
      int count = Random.Shared.Next(5, 21);

      // Получаем X уже существующих точек.
      HashSet<double> usedX = new HashSet<double>(
          ReadPointsFromTable().Select(point => point.X));

      List<DataPoint> newPoints = new List<DataPoint>();

      // Генерируем новые точки с уникальными X.
      while (newPoints.Count < count)
      {
        double x = Random.Shared.Next(-10000, 10001) / 100.0;
        double y = Random.Shared.Next(-10000, 10001) / 100.0;

        if (usedX.Add(x))
        {
          newPoints.Add(new DataPoint(x, y));
        }
      }

      // Добавляем новые точки после существующих.
      AppendImportedPoints(newPoints);
    }
  }
}