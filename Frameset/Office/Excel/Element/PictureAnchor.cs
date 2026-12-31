namespace Frameset.Office.Excel.Element
{
    public class PictureAnchor
    {
        public static readonly int EMU_PER_PIXEL = 9525;
        private readonly int fromCol;
        private readonly int fromColOff;
        private readonly int fromRow;
        private readonly int fromRowOff;
        private readonly int? toCol;
        private readonly int? toColOff;
        private readonly int? toRow;
        private readonly int? toRowOff;

        private readonly long widthEmu;
        private readonly long heightEmu;
        public static PictureAnchor OneCellAnchor(int row, int col, int widthPx, int heightPx)
        {
            return new PictureAnchor(col, 0, row, 0, null, null, null, null, (long)widthPx * EMU_PER_PIXEL, (long)heightPx * EMU_PER_PIXEL);
        }

        private PictureAnchor(int fromCol, int fromColOff, int fromRow, int fromRowOff, int? toCol, int? toColOff, int? toRow, int? toRowOff, long widthEmu, long heightEmu)
        {
            this.fromCol = fromCol;
            this.fromColOff = fromColOff;
            this.fromRow = fromRow;
            this.fromRowOff = fromRowOff;
            this.toCol = toCol;
            this.toColOff = toColOff;
            this.toRow = toRow;
            this.toRowOff = toRowOff;
            this.widthEmu = widthEmu;
            this.heightEmu = heightEmu;
        }
    }
}
