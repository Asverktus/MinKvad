using System;
using System.Collections.Generic;
using MinKvad.Models;

namespace MinKvad.Calculations
{
  public static class LeastSquaresCalculator
  {
    public static ApproximationResult Calculate(
        IReadOnlyList<DataPoint> points,
        int degree)
    {
      if (points == null)
        throw new ArgumentNullException(nameof(points));

      if (degree != 1 && degree != 2)
        throw new ArgumentException(
            "Допустимая степень полинома: 1 или 2.");

      int coefficientCount = degree + 1;

      if (points.Count < coefficientCount)
        throw new ArgumentException(
            $"Для полинома степени {degree} необходимо минимум " +
            $"{coefficientCount} точки.");

      HashSet<double> uniqueX = new HashSet<double>();

      foreach (DataPoint point in points)
      {
        if (!double.IsFinite(point.X) ||
            !double.IsFinite(point.Y))
        {
          throw new ArgumentException(
              "Координаты точек должны быть конечными числами.");
        }

        uniqueX.Add(point.X);
      }

      if (uniqueX.Count < coefficientCount)
      {
        throw new ArgumentException(
            degree == 1
                ? "Для построения прямой необходимо минимум " +
                  "2 различных значения X."
                : "Для построения параболы необходимо минимум " +
                  "3 различных значения X.");
      }

      // Формируем нормальную систему уравнений МНК.
      double[,] matrix = new double[coefficientCount, coefficientCount];
      double[] rightSide = new double[coefficientCount];

      for (int row = 0; row < coefficientCount; row++)
      {
        for (int column = 0; column < coefficientCount; column++)
        {
          double sum = 0;

          foreach (DataPoint point in points)
          {
            sum += Math.Pow(point.X, row + column);
          }

          matrix[row, column] = sum;
        }

        double rightSum = 0;

        foreach (DataPoint point in points)
        {
          rightSum += point.Y * Math.Pow(point.X, row);
        }

        rightSide[row] = rightSum;
      }

      // Решаем нормальную систему методом Гаусса.
      double[] coefficients = SolveSystem(
          matrix,
          rightSide,
          coefficientCount);

      // Вычисляем сумму квадратов ошибок.
      double sumSquaredErrors = 0;

      foreach (DataPoint point in points)
      {
        double predicted = 0;

        for (int i = 0; i < coefficients.Length; i++)
        {
          predicted += coefficients[i] *
                       Math.Pow(point.X, i);
        }

        double error = point.Y - predicted;
        sumSquaredErrors += error * error;
      }

      if (!double.IsFinite(sumSquaredErrors))
        throw new ArithmeticException(
            "Не удалось получить конечное значение ошибки.");

      return new ApproximationResult(
          degree,
          coefficients,
          sumSquaredErrors);
    }

    private static double[] SolveSystem(
        double[,] matrix,
        double[] rightSide,
        int size)
    {
      double[,] augmented = new double[size, size + 1];

      for (int row = 0; row < size; row++)
      {
        for (int column = 0; column < size; column++)
        {
          augmented[row, column] = matrix[row, column];
        }

        augmented[row, size] = rightSide[row];
      }

      // Прямой ход метода Гаусса.
      for (int column = 0; column < size; column++)
      {
        int pivotRow = column;

        for (int row = column + 1; row < size; row++)
        {
          if (Math.Abs(augmented[row, column]) >
              Math.Abs(augmented[pivotRow, column]))
          {
            pivotRow = row;
          }
        }

        double pivot = augmented[pivotRow, column];

        if (!double.IsFinite(pivot) || Math.Abs(pivot) < 1e-12)
        {
          throw new InvalidOperationException(
              "Невозможно выполнить аппроксимацию. " +
              "Исходные точки не позволяют определить " +
              "коэффициенты полинома выбранной степени.");
        }

        // Переставляем строки.
        for (int j = column; j <= size; j++)
        {
          double temp = augmented[column, j];
          augmented[column, j] = augmented[pivotRow, j];
          augmented[pivotRow, j] = temp;
        }

        // Обнуляем элементы ниже главного элемента.
        for (int row = column + 1; row < size; row++)
        {
          double factor =
              augmented[row, column] /
              augmented[column, column];

          for (int j = column; j <= size; j++)
          {
            augmented[row, j] -=
                factor * augmented[column, j];
          }
        }
      }

      // Обратный ход метода Гаусса.
      double[] result = new double[size];

      for (int row = size - 1; row >= 0; row--)
      {
        double value = augmented[row, size];

        for (int column = row + 1; column < size; column++)
        {
          value -= augmented[row, column] * result[column];
        }

        result[row] = value / augmented[row, row];

        if (!double.IsFinite(result[row]))
        {
          throw new ArithmeticException(
              "Получены некорректные коэффициенты.");
        }
      }

      return result;
    }
  }
}