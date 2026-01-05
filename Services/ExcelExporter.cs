using BomMaster.Models;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace BomMaster.Services
{
    public static class ExcelExporter
    {
        public static void ExportBom(ObservableCollection<BomItem> rootItems, string filePath)
        {
            using (var workbook = new XLWorkbook())
            {
                // 1. Munkalap: Összesített Jegyzék
                CreateSummarySheet(workbook, rootItems);

                // 2. Munkalap: Fa Struktúra
                CreateTreeSheet(workbook, rootItems);

                workbook.SaveAs(filePath);
            }
        }

        // --- 1. MUNKALAP: ÖSSZESÍTŐ ---
        private static void CreateSummarySheet(XLWorkbook workbook, ObservableCollection<BomItem> rootItems)
        {
            var sheet = workbook.Worksheets.Add("Összesített Jegyzék");

            // Mezőnevek
            sheet.Cell(1, 1).Value = "Cikkszám";
            sheet.Cell(1, 2).Value = "Megnevezés";
            sheet.Cell(1, 3).Value = "Össz. Mennyiség";
            sheet.Cell(1, 4).Value = "Egységár";
            sheet.Cell(1, 5).Value = "Össz. Ár";

            var headerRange = sheet.Range("A1:E1");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            // Adatok összegyűjtése
            var flatList = new List<BomItem>();
            foreach (var item in rootItems)
            {
                CollectItemsRecursively(item, flatList);
            }

            var groupedItems = flatList
                .Where(x => x.Article != null)
                .GroupBy(x => x.Article.Sku)
                .Select(g => new
                {
                    Sku = g.Key,
                    Name = g.First().Article.Name,
                    TotalQty = g.Sum(x => x.Quantity),
                    UnitPrice = g.First().Article.Price,
                    TotalPrice = g.Sum(x => x.Quantity * x.Article.Price)
                })
                .OrderBy(x => x.Name)
                .ToList();

            // Kiírás
            int row = 2;
            foreach (var item in groupedItems)
            {
                // SetValue használata a típusbiztonság érdekében
                sheet.Cell(row, 1).Value = item.Sku;
                sheet.Cell(row, 2).Value = item.Name;
                sheet.Cell(row, 3).Value = item.TotalQty;
                sheet.Cell(row, 4).Value = item.UnitPrice;
                sheet.Cell(row, 5).Value = item.TotalPrice;

                sheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0 Ft";
                sheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0 Ft";

                row++;
            }

            sheet.Columns().AdjustToContents();
        }

        private static void CollectItemsRecursively(BomItem current, List<BomItem> list)
        {
            if (current.Article != null)
            {
                list.Add(current);
            }

            foreach (var child in current.Children)
            {
                CollectItemsRecursively(child, list);
            }
        }

        // --- 2. MUNKALAP: FA STRUKTÚRA ---
        private static void CreateTreeSheet(XLWorkbook workbook, ObservableCollection<BomItem> rootItems)
        {
            var sheet = workbook.Worksheets.Add("Fa Struktúra");

            sheet.Cell(1, 1).Value = "Struktúra / Megnevezés";
            sheet.Cell(1, 2).Value = "Típus";
            sheet.Cell(1, 3).Value = "Cikkszám";
            sheet.Cell(1, 4).Value = "Menny.";
            sheet.Cell(1, 5).Value = "Egységár";
            sheet.Cell(1, 6).Value = "Részösszeg";

            var headerRange = sheet.Range("A1:F1");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;

            int currentRow = 2;

            foreach (var item in rootItems)
            {
                WriteTreeItem(sheet, item, 0, ref currentRow);
            }

            sheet.Columns().AdjustToContents();
        }

        private static void WriteTreeItem(IXLWorksheet sheet, BomItem item, int depth, ref int row)
        {
            sheet.Cell(row, 1).Value = item.Name;
            sheet.Cell(row, 1).Style.Alignment.Indent = depth * 2;

            bool isGroup = item.Article == null;
            sheet.Cell(row, 2).Value = isGroup ? "📁 Csoport" : "🔩 Cikk";

            
            if (item.Article?.Sku != null)
                sheet.Cell(row, 3).Value = item.Article.Sku;
            else
                sheet.Cell(row, 3).Value = "-";

            sheet.Cell(row, 4).Value = item.Quantity;

            double unitPrice = item.Article?.Price ?? 0;
            
            if (unitPrice > 0)
                sheet.Cell(row, 5).Value = unitPrice;
            else
                sheet.Cell(row, 5).Value = "-"; 

            sheet.Cell(row, 6).Value = item.TotalPrice;

            if (isGroup)
            {
                sheet.Range(row, 1, row, 6).Style.Font.Bold = true;
                sheet.Range(row, 1, row, 6).Style.Fill.BackgroundColor = XLColor.WhiteSmoke;
            }
            sheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0 Ft";
            sheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0 Ft";

            row++;

            foreach (var child in item.Children)
            {
                WriteTreeItem(sheet, child, depth + 1, ref row);
            }
        }
    }
}