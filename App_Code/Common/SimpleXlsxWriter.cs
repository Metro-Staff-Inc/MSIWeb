using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Text;

/// <summary>
/// Minimal multi-sheet .xlsx writer. No third-party library: it uses System.IO.Packaging
/// (WindowsBase, part of the .NET Framework) and writes the worksheet XML by hand.
/// Supports text cells, numeric cells, date cells and a bold style. That is all the
/// Daily Labor Report needs; it is not a general spreadsheet library.
/// </summary>
namespace MSI.Web.MSINet.Common
{
    public enum XlsxStyle
    {
        General = 0,
        Bold = 1,
        Date = 2,
        /// <summary>Date shown as mm/dd/yyyy with leading zeros.</summary>
        DateMDY = 3
    }

    public class XlsxCell
    {
        public bool IsNumber;
        public bool IsEmpty;
        public decimal Number;
        public string Text;
        public XlsxStyle Style;

        public static XlsxCell Empty()
        {
            XlsxCell c = new XlsxCell();
            c.IsEmpty = true;
            return c;
        }

        public static XlsxCell Str(string text)
        {
            return Str(text, XlsxStyle.General);
        }

        public static XlsxCell Str(string text, XlsxStyle style)
        {
            XlsxCell c = new XlsxCell();
            c.Text = text == null ? string.Empty : text;
            c.Style = style;
            return c;
        }

        public static XlsxCell Num(decimal value)
        {
            return Num(value, XlsxStyle.General);
        }

        public static XlsxCell Num(decimal value, XlsxStyle style)
        {
            XlsxCell c = new XlsxCell();
            c.IsNumber = true;
            c.Number = value;
            c.Style = style;
            return c;
        }

        /// <summary>A real Excel date (serial number) shown with the short-date format.</summary>
        public static XlsxCell Date(DateTime value)
        {
            return Date(value, XlsxStyle.Date);
        }

        public static XlsxCell Date(DateTime value, XlsxStyle style)
        {
            XlsxCell c = new XlsxCell();
            c.IsNumber = true;
            c.Number = (decimal)(value.Date - new DateTime(1899, 12, 30)).Days;
            c.Style = style;
            return c;
        }
    }

    public class XlsxSheet
    {
        public string Name;
        public List<XlsxCell[]> Rows = new List<XlsxCell[]>();
        /// <summary>Optional. Index 0 = column A. Use 0 for "leave at default width".</summary>
        public double[] ColumnWidths;
        /// <summary>Optional. Number of rows at the top that stay in place when scrolling (0 = none).</summary>
        public int FreezeRows = 0;
        /// <summary>Optional. Cell ranges to merge, e.g. "A1:E1".</summary>
        public List<string> MergeRanges = new List<string>();

        public XlsxSheet(string name)
        {
            Name = name;
        }
    }

    public static class SimpleXlsxWriter
    {
        private const string NsMain = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string NsRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string CtWorkbook = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml";
        private const string CtWorksheet = "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml";
        private const string CtStyles = "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml";
        private const string XmlHeader = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n";

        public static byte[] Write(IList<XlsxSheet> sheets)
        {
            if (sheets == null || sheets.Count == 0)
            {
                throw new ArgumentException("A workbook needs at least one sheet.");
            }

            List<string> names = BuildUniqueSheetNames(sheets);

            using (MemoryStream ms = new MemoryStream())
            {
                using (Package package = Package.Open(ms, FileMode.Create, FileAccess.ReadWrite))
                {
                    Uri workbookUri = PackUriHelper.CreatePartUri(new Uri("/xl/workbook.xml", UriKind.Relative));
                    PackagePart workbookPart = package.CreatePart(workbookUri, CtWorkbook, CompressionOption.Normal);
                    package.CreateRelationship(workbookUri, TargetMode.Internal, NsRel + "/officeDocument", "rId1");

                    StringBuilder wb = new StringBuilder();
                    wb.Append(XmlHeader);
                    wb.Append("<workbook xmlns=\"").Append(NsMain).Append("\" xmlns:r=\"").Append(NsRel).Append("\"><bookViews><workbookView/></bookViews><sheets>");

                    for (int i = 0; i < sheets.Count; i++)
                    {
                        string relId = "rId" + (i + 1).ToString(CultureInfo.InvariantCulture);
                        string partName = "worksheets/sheet" + (i + 1).ToString(CultureInfo.InvariantCulture) + ".xml";

                        Uri sheetUri = PackUriHelper.CreatePartUri(new Uri("/xl/" + partName, UriKind.Relative));
                        PackagePart sheetPart = package.CreatePart(sheetUri, CtWorksheet, CompressionOption.Normal);
                        WritePart(sheetPart, BuildSheetXml(sheets[i]));
                        workbookPart.CreateRelationship(new Uri(partName, UriKind.Relative), TargetMode.Internal, NsRel + "/worksheet", relId);

                        wb.Append("<sheet name=\"").Append(EscapeXml(names[i])).Append("\" sheetId=\"")
                          .Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append("\" r:id=\"").Append(relId).Append("\"/>");
                    }

                    wb.Append("</sheets></workbook>");
                    WritePart(workbookPart, wb.ToString());

                    Uri stylesUri = PackUriHelper.CreatePartUri(new Uri("/xl/styles.xml", UriKind.Relative));
                    PackagePart stylesPart = package.CreatePart(stylesUri, CtStyles, CompressionOption.Normal);
                    WritePart(stylesPart, BuildStylesXml());
                    workbookPart.CreateRelationship(new Uri("styles.xml", UriKind.Relative), TargetMode.Internal, NsRel + "/styles",
                        "rId" + (sheets.Count + 1).ToString(CultureInfo.InvariantCulture));
                }

                return ms.ToArray();
            }
        }

        private static void WritePart(PackagePart part, string xml)
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(xml);
            using (Stream stream = part.GetStream(FileMode.Create, FileAccess.Write))
            {
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        private static string BuildStylesXml()
        {
            // cellXfs index must match the XlsxStyle enum: 0 General, 1 Bold, 2 Date (built-in format 14 = short date),
            // 3 DateMDY (custom format 164 = mm/dd/yyyy).
            StringBuilder sb = new StringBuilder();
            sb.Append(XmlHeader);
            sb.Append("<styleSheet xmlns=\"").Append(NsMain).Append("\">");
            sb.Append("<numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"mm/dd/yyyy\"/></numFmts>");
            sb.Append("<fonts count=\"2\">");
            sb.Append("<font><sz val=\"10\"/><name val=\"Arial\"/></font>");
            sb.Append("<font><b/><sz val=\"10\"/><name val=\"Arial\"/></font>");
            sb.Append("</fonts>");
            sb.Append("<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>");
            sb.Append("<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>");
            sb.Append("<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>");
            sb.Append("<cellXfs count=\"4\">");
            sb.Append("<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>");
            sb.Append("<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>");
            sb.Append("<xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>");
            sb.Append("<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>");
            sb.Append("</cellXfs>");
            sb.Append("<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>");
            sb.Append("</styleSheet>");
            return sb.ToString();
        }

        private static string BuildSheetXml(XlsxSheet sheet)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(XmlHeader);
            sb.Append("<worksheet xmlns=\"").Append(NsMain).Append("\">");

            if (sheet.FreezeRows > 0)
            {
                string split = sheet.FreezeRows.ToString(CultureInfo.InvariantCulture);
                string firstScrollingCell = "A" + (sheet.FreezeRows + 1).ToString(CultureInfo.InvariantCulture);
                sb.Append("<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"").Append(split)
                  .Append("\" topLeftCell=\"").Append(firstScrollingCell)
                  .Append("\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews>");
            }

            StringBuilder cols = new StringBuilder();
            if (sheet.ColumnWidths != null)
            {
                for (int c = 0; c < sheet.ColumnWidths.Length; c++)
                {
                    if (sheet.ColumnWidths[c] > 0)
                    {
                        string colNumber = (c + 1).ToString(CultureInfo.InvariantCulture);
                        cols.Append("<col min=\"").Append(colNumber).Append("\" max=\"").Append(colNumber)
                            .Append("\" width=\"").Append(sheet.ColumnWidths[c].ToString("0.####", CultureInfo.InvariantCulture))
                            .Append("\" customWidth=\"1\"/>");
                    }
                }
            }
            if (cols.Length > 0)
            {
                sb.Append("<cols>").Append(cols.ToString()).Append("</cols>");
            }

            sb.Append("<sheetData>");
            for (int r = 0; r < sheet.Rows.Count; r++)
            {
                XlsxCell[] row = sheet.Rows[r];
                string rowNumber = (r + 1).ToString(CultureInfo.InvariantCulture);
                sb.Append("<row r=\"").Append(rowNumber).Append("\">");

                if (row != null)
                {
                    for (int c = 0; c < row.Length; c++)
                    {
                        XlsxCell cell = row[c];
                        if (cell == null || cell.IsEmpty)
                        {
                            continue;
                        }

                        sb.Append("<c r=\"").Append(ColumnLetters(c)).Append(rowNumber).Append("\"");
                        if (cell.Style != XlsxStyle.General)
                        {
                            sb.Append(" s=\"").Append(((int)cell.Style).ToString(CultureInfo.InvariantCulture)).Append("\"");
                        }

                        if (cell.IsNumber)
                        {
                            sb.Append("><v>").Append(cell.Number.ToString(CultureInfo.InvariantCulture)).Append("</v></c>");
                        }
                        else
                        {
                            sb.Append(" t=\"inlineStr\"><is><t xml:space=\"preserve\">").Append(EscapeXml(cell.Text)).Append("</t></is></c>");
                        }
                    }
                }

                sb.Append("</row>");
            }
            sb.Append("</sheetData>");

            if (sheet.MergeRanges != null && sheet.MergeRanges.Count > 0)
            {
                sb.Append("<mergeCells count=\"").Append(sheet.MergeRanges.Count.ToString(CultureInfo.InvariantCulture)).Append("\">");
                foreach (string range in sheet.MergeRanges)
                {
                    sb.Append("<mergeCell ref=\"").Append(EscapeXml(range)).Append("\"/>");
                }
                sb.Append("</mergeCells>");
            }

            sb.Append("</worksheet>");
            return sb.ToString();
        }

        private static string ColumnLetters(int zeroBasedIndex)
        {
            string letters = string.Empty;
            int n = zeroBasedIndex + 1;
            while (n > 0)
            {
                int remainder = (n - 1) % 26;
                letters = (char)('A' + remainder) + letters;
                n = (n - 1) / 26;
            }
            return letters;
        }

        private static string EscapeXml(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(value.Length + 8);
            foreach (char ch in value)
            {
                switch (ch)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&apos;"); break;
                    default:
                        // Drop characters that are illegal in XML 1.0 (control characters, lone surrogates, FFFE/FFFF).
                        if (ch == '\t' || ch == '\n' || ch == '\r' || (ch >= 0x20 && ch < 0xD800) || (ch >= 0xE000 && ch <= 0xFFFD))
                        {
                            sb.Append(ch);
                        }
                        break;
                }
            }
            return sb.ToString();
        }

        /// <summary>Excel sheet names: 1-31 characters, none of : \ / ? * [ ], unique ignoring case.</summary>
        private static List<string> BuildUniqueSheetNames(IList<XlsxSheet> sheets)
        {
            List<string> result = new List<string>();
            Dictionary<string, bool> used = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < sheets.Count; i++)
            {
                string raw = sheets[i].Name == null ? string.Empty : sheets[i].Name;
                StringBuilder clean = new StringBuilder();
                foreach (char ch in raw)
                {
                    if (ch == ':' || ch == '\\' || ch == '/' || ch == '?' || ch == '*' || ch == '[' || ch == ']' || ch < 0x20)
                    {
                        clean.Append(' ');
                    }
                    else
                    {
                        clean.Append(ch);
                    }
                }

                string name = clean.ToString().Trim().Trim('\'');
                if (name.Length == 0)
                {
                    name = "Sheet" + (i + 1).ToString(CultureInfo.InvariantCulture);
                }
                if (name.Length > 31)
                {
                    name = name.Substring(0, 31);
                }

                string candidate = name;
                int suffix = 2;
                while (used.ContainsKey(candidate))
                {
                    string tail = " (" + suffix.ToString(CultureInfo.InvariantCulture) + ")";
                    int keep = Math.Min(name.Length, 31 - tail.Length);
                    candidate = name.Substring(0, keep) + tail;
                    suffix++;
                }

                used.Add(candidate, true);
                result.Add(candidate);
            }

            return result;
        }
    }
}
