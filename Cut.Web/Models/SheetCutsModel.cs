using System;
using System.Collections.Generic;
using Cut.Data;

namespace Cut.Web.Models
{
    public class SheetList
    {
        public int MaxCutOff { get; set; } = 0;
        public int BladeWidth { get; set; } = 0;
        public Cut.Data.Size SheetSize { get; set; }

        public IList<Cut.Data.Sheets.SheetContainer> Sheets { get; set; }

        public IList<Cut.Data.SheetCut> WrongSheets { get; set; }
    }

    public class SheetRenderModel
    {
        public Cut.Data.Sheets.SheetContainer Sheet { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public bool IsRoot { get; set; }
    }
}
