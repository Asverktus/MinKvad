namespace MinKvad.Models
{
  public class ApproximationResult
  {
    public int Degree { get; set; }

    public double[] Coefficients { get; set; }

    public double SumSquaredErrors { get; set; }

    public ApproximationResult(
        int degree,
        double[] coefficients,
        double sumSquaredErrors)
    {
      Degree = degree;
      Coefficients = coefficients;
      SumSquaredErrors = sumSquaredErrors;
    }

    public double Calculate(double x)
    {
      double result = 0;

      for (int i = 0; i < Coefficients.Length; i++)
      {
        result += Coefficients[i] * Math.Pow(x, i);
      }

      return result;
    }
  }
}