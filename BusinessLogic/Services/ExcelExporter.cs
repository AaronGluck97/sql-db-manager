using System.Data;
using System.Globalization;
using System.Security;
using System.Text;

namespace SqlDbManager.BusinessLogic.Services;

public static class ExcelExporter
{
    public static void Export(DataTable table, string filePath)
    {
        var columns = table.Columns.Cast<DataColumn>()
            .Where(column => column.ColumnName != "__rowid")
            .ToList();

        var builder = new StringBuilder();
        builder.AppendLine("""<?xml version="1.0"?>""");
        builder.AppendLine("""<?mso-application progid="Excel.Sheet"?>""");
        builder.AppendLine("""<Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">""");
        builder.AppendLine("""<Worksheet ss:Name="Export"><Table>""");
        builder.AppendLine("<Row>");

        foreach (var column in columns)
        {
            builder.AppendLine($"<Cell><Data ss:Type=\"String\">{SecurityElement.Escape(column.ColumnName)}</Data></Cell>");
        }

        builder.AppendLine("</Row>");

        foreach (DataRow row in table.Rows)
        {
            if (row.RowState == DataRowState.Deleted)
            {
                continue;
            }

            builder.AppendLine("<Row>");
            foreach (var column in columns)
            {
                var value = Convert.ToString(row[column], CultureInfo.InvariantCulture) ?? string.Empty;
                builder.AppendLine($"<Cell><Data ss:Type=\"String\">{SecurityElement.Escape(value)}</Data></Cell>");
            }

            builder.AppendLine("</Row>");
        }

        builder.AppendLine("</Table></Worksheet></Workbook>");
        File.WriteAllText(filePath, builder.ToString(), Encoding.UTF8);
    }
}
