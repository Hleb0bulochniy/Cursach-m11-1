using System.Collections.Generic;
using System.Text;

public class GraphImportValidationReport
{
    private readonly List<string> checks = new List<string>();

    public GraphConnectivityReport Connectivity { get; set; }
    public bool AllChecksPassed { get; private set; }

    public GraphImportValidationReport()
    {
        AllChecksPassed = true;
    }

    public void AddPassed(string description)
    {
        checks.Add("[OK] " + description);
    }

    public void AddFailed(string description)
    {
        checks.Add("[ОШИБКА] " + description);
        AllChecksPassed = false;
    }

    public void AddWarning(string description)
    {
        checks.Add("[ВНИМАНИЕ] " + description);
    }

    public override string ToString()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("РЕЗУЛЬТАТЫ ПРОВЕРОК ИМПОРТА");

        for (int i = 0; i < checks.Count; i++)
            sb.AppendLine(checks[i]);

        if (Connectivity != null)
        {
            sb.AppendLine("Всего вершин: " + Connectivity.VertexCount);
            sb.AppendLine("Вершин без связей: " + Connectivity.IsolatedCount);

            if (Connectivity.IsolatedCount > 0)
            {
                sb.Append("Номера изолированных вершин: ");
                sb.AppendLine(string.Join(", ", Connectivity.IsolatedVertices));
            }
        }

        sb.AppendLine(AllChecksPassed
            ? "Итог: все проверки пройдены."
            : "Итог: обнаружены ошибки. Данные загружены для просмотра, если их структура корректна.");

        return sb.ToString();
    }
}
