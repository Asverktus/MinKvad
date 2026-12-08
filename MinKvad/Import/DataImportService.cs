using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ClosedXML.Excel;
using MinKvad.Models;

namespace MinKvad.Import
{
  public static class DataImportService
  {
    private static readonly HttpClient HttpClient = new HttpClient();

    // Загрузка данных из Excel.
    public static List<DataPoint> LoadExcel(string filePath)
    {
      List<DataPoint> points = new();

      using XLWorkbook workbook = new XLWorkbook(filePath);

      var worksheet = workbook.Worksheets.FirstOrDefault();

      if (worksheet == null)
        throw new InvalidOperationException(
            "В Excel-файле нет листов.");

      var usedRange = worksheet.RangeUsed();

      if (usedRange == null)
        return points;

      int lastRow = usedRange.RangeAddress.LastAddress.RowNumber;

      for (int row = 1; row <= lastRow; row++)
      {
        string xText = worksheet.Cell(row, 1).GetFormattedString();
        string yText = worksheet.Cell(row, 2).GetFormattedString();

        bool xValid = TryParseNumber(xText, out double x);
        bool yValid = TryParseNumber(yText, out double y);

        // Если обе координаты пустые или некорректные,
        // пропускаем строку.
        if (!xValid && !yValid)
          continue;

        // Некорректная или пустая координата заменяется нулём.
        points.Add(new DataPoint(
            xValid ? x : 0,
            yValid ? y : 0));
      }

      return points;
    }

    // Загрузка данных из Google Таблиц.
    public static async Task<List<DataPoint>> LoadGoogleSheetsAsync(
        string googleUrl)
    {
      string exportUrl = CreateGoogleCsvUrl(googleUrl);

      using HttpResponseMessage response =
          await HttpClient.GetAsync(exportUrl);

      response.EnsureSuccessStatusCode();

      string csv = await response.Content.ReadAsStringAsync();

      if (csv.Contains("<html", StringComparison.OrdinalIgnoreCase) ||
          csv.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase))
      {
        throw new InvalidOperationException(
            "Google Таблица недоступна для чтения. " +
            "Проверьте настройки доступа: таблица должна быть " +
            "доступна всем, у кого есть ссылка, для просмотра.");
      }

      return ParseCsv(csv);
    }

    // Преобразование обычной ссылки Google Таблицы
    // в ссылку для скачивания CSV.
    private static string CreateGoogleCsvUrl(string googleUrl)
    {
      Match match = Regex.Match(
          googleUrl,
          @"docs\.google\.com/spreadsheets/d/([a-zA-Z0-9_-]+)");

      if (!match.Success)
      {
        throw new ArgumentException(
            "Указана некорректная ссылка Google Таблицы.");
      }

      string spreadsheetId = match.Groups[1].Value;

      Match gidMatch = Regex.Match(
          googleUrl,
          @"(?:[?&#]gid=)(\d+)");

      string gid = gidMatch.Success
          ? gidMatch.Groups[1].Value
          : "0";

      return
          $"https://docs.google.com/spreadsheets/d/{spreadsheetId}" +
          $"/export?format=csv&gid={gid}";
    }

    // Разбор CSV с поддержкой кавычек и запятых внутри ячеек.
    private static List<DataPoint> ParseCsv(string csv)
    {
      List<DataPoint> points = new();

      List<List<string>> rows = new();
      List<string> currentRow = new();
      StringBuilder currentField = new();

      bool insideQuotes = false;

      for (int i = 0; i < csv.Length; i++)
      {
        char character = csv[i];

        if (insideQuotes)
        {
          if (character == '"')
          {
            if (i + 1 < csv.Length && csv[i + 1] == '"')
            {
              currentField.Append('"');
              i++;
            }
            else
            {
              insideQuotes = false;
            }
          }
          else
          {
            currentField.Append(character);
          }
        }
        else
        {
          if (character == '"' && currentField.Length == 0)
          {
            insideQuotes = true;
          }
          else if (character == ',')
          {
            currentRow.Add(currentField.ToString());
            currentField.Clear();
          }
          else if (character == '\r' || character == '\n')
          {
            currentRow.Add(currentField.ToString());
            currentField.Clear();

            rows.Add(currentRow);
            currentRow = new();

            if (character == '\r' &&
                i + 1 < csv.Length &&
                csv[i + 1] == '\n')
            {
              i++;
            }
          }
          else
          {
            currentField.Append(character);
          }
        }
      }

      if (currentField.Length > 0 || currentRow.Count > 0)
      {
        currentRow.Add(currentField.ToString());
        rows.Add(currentRow);
      }

      foreach (List<string> row in rows)
      {
        string xText = row.Count > 0 ? row[0] : "";
        string yText = row.Count > 1 ? row[1] : "";

        bool xValid = TryParseNumber(xText, out double x);
        bool yValid = TryParseNumber(yText, out double y);

        if (!xValid && !yValid)
          continue;

        points.Add(new DataPoint(
            xValid ? x : 0,
            yValid ? y : 0));
      }

      return points;
    }

    private static bool TryParseNumber(
        string value,
        out double result)
    {
      return double.TryParse(
                 value,
                 NumberStyles.Float | NumberStyles.AllowThousands,
                 CultureInfo.CurrentCulture,
                 out result)
             ||
             double.TryParse(
                 value,
                 NumberStyles.Float | NumberStyles.AllowThousands,
                 CultureInfo.InvariantCulture,
                 out result);
    }
  }
}