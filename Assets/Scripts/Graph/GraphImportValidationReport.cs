using System.Collections.Generic;
using System.Text;

public class GraphImportValidationReport
{
    private readonly List<string> checks = new List<string>();

    public GraphConnectivityReport Connectivity { get; set; }
    public ConsumerSourceReachabilityReport ConsumerSourceReachability { get; set; }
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
        checks.Add("[ИНФО] " + description);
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

        if (ConsumerSourceReachability != null)
        {
            sb.AppendLine();
            sb.AppendLine("СВЯЗЬ ПОТРЕБИТЕЛЕЙ С ИСТОЧНИКАМИ");
            sb.AppendLine("Потребителей: " + ConsumerSourceReachability.ConsumerCount);
            sb.AppendLine("Могут дойти до источника через точки: " +
                          ConsumerSourceReachability.ReachableConsumerCount);
            sb.AppendLine("Не могут дойти до источника: " +
                          ConsumerSourceReachability.UnreachableConsumers.Count);

            if (ConsumerSourceReachability.ReachedSources.Count > 0)
            {
                sb.AppendLine("Найденные пути (потребитель -> доступный источник):");
                foreach (KeyValuePair<string, string> item in ConsumerSourceReachability.ReachedSources)
                    sb.AppendLine("  " + item.Key + " -> " + item.Value);
            }

            if (ConsumerSourceReachability.UnreachableConsumers.Count > 0)
            {
                sb.AppendLine("Потребители без пути к источнику:");
                for (int i = 0; i < ConsumerSourceReachability.UnreachableConsumers.Count; i++)
                    sb.AppendLine("  " + ConsumerSourceReachability.UnreachableConsumers[i]);
            }
        }

        /*sb.AppendLine(AllChecksPassed
            ? "Итог: обязательные проверки пройдены. Информационные замечания не блокируют работу."
            : "Итог: обнаружены ошибки обязательных проверок.");*/

        return sb.ToString();
    }
}
