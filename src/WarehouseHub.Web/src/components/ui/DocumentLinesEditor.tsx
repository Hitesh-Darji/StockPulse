import AddIcon from '@mui/icons-material/Add';
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined';
import { Box, Button, IconButton, MenuItem, Stack, TextField, Typography } from '@mui/material';
import type { ProductItem } from '../../types/management';

export type PoLine = { productPublicId: string; quantity: number; unitPrice: number };
export type GrLine = { productPublicId: string; quantity: number };
export type TransferLine = { productPublicId: string; quantity: number };
export type AdjustmentLine = { productPublicId: string; quantityChange: number };

type LineMode = 'purchase' | 'receipt' | 'transfer' | 'adjustment';

type DocumentLinesEditorProps = {
  mode: LineMode;
  products: ProductItem[];
  lineError?: string | null;
  purchaseLines?: PoLine[];
  receiptLines?: GrLine[];
  transferLines?: TransferLine[];
  adjustmentLines?: AdjustmentLine[];
  onPurchaseChange?: (lines: PoLine[]) => void;
  onReceiptChange?: (lines: GrLine[]) => void;
  onTransferChange?: (lines: TransferLine[]) => void;
  onAdjustmentChange?: (lines: AdjustmentLine[]) => void;
};

export function DocumentLinesEditor(props: DocumentLinesEditorProps) {
  const { mode, products, lineError } = props;

  const addLine = () => {
    if (mode === 'purchase') {
      props.onPurchaseChange?.([...(props.purchaseLines ?? []), { productPublicId: '', quantity: 1, unitPrice: 0 }]);
    } else if (mode === 'receipt') {
      props.onReceiptChange?.([...(props.receiptLines ?? []), { productPublicId: '', quantity: 1 }]);
    } else if (mode === 'transfer') {
      props.onTransferChange?.([...(props.transferLines ?? []), { productPublicId: '', quantity: 1 }]);
    } else {
      props.onAdjustmentChange?.([...(props.adjustmentLines ?? []), { productPublicId: '', quantityChange: 0 }]);
    }
  };

  const removeLine = (index: number) => {
    if (mode === 'purchase') props.onPurchaseChange?.((props.purchaseLines ?? []).filter((_, i) => i !== index));
    else if (mode === 'receipt') props.onReceiptChange?.((props.receiptLines ?? []).filter((_, i) => i !== index));
    else if (mode === 'transfer') props.onTransferChange?.((props.transferLines ?? []).filter((_, i) => i !== index));
    else props.onAdjustmentChange?.((props.adjustmentLines ?? []).filter((_, i) => i !== index));
  };

  const lines = mode === 'purchase' ? props.purchaseLines
    : mode === 'receipt' ? props.receiptLines
    : mode === 'transfer' ? props.transferLines
    : props.adjustmentLines;

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
        <Typography variant="subtitle2">Line Items</Typography>
        <Button size="small" startIcon={<AddIcon />} onClick={addLine}>Add Line</Button>
      </Box>
      <Stack spacing={1.5}>
        {lineError && (
          <Typography variant="body2" color="error">{lineError}</Typography>
        )}
        {(lines ?? []).map((line, index) => (
          <Box key={index} sx={{
            display: 'grid',
            gridTemplateColumns: mode === 'purchase' ? '1fr 100px 100px auto' : '1fr 120px auto',
            gap: 1,
            alignItems: 'center',
          }}>
            <TextField
              select
              size="small"
              label="Product"
              required
              value={(line as { productPublicId: string }).productPublicId}
              slotProps={{ select: { displayEmpty: true } }}
              onChange={(e) => {
                const pid = e.target.value;
                if (mode === 'purchase' && props.purchaseLines) {
                  const next = [...props.purchaseLines];
                  next[index] = { ...next[index], productPublicId: pid };
                  props.onPurchaseChange?.(next);
                } else if (mode === 'receipt' && props.receiptLines) {
                  const next = [...props.receiptLines];
                  next[index] = { ...next[index], productPublicId: pid };
                  props.onReceiptChange?.(next);
                } else if (mode === 'transfer' && props.transferLines) {
                  const next = [...props.transferLines];
                  next[index] = { ...next[index], productPublicId: pid };
                  props.onTransferChange?.(next);
                } else if (props.adjustmentLines) {
                  const next = [...props.adjustmentLines];
                  next[index] = { ...next[index], productPublicId: pid };
                  props.onAdjustmentChange?.(next);
                }
              }}
            >
              <MenuItem value="" disabled><em>Select product…</em></MenuItem>
              {products.map((p) => <MenuItem key={p.publicId} value={p.publicId}>{p.name} ({p.sku})</MenuItem>)}
            </TextField>
            {mode === 'purchase' && props.purchaseLines && (
              <>
                <TextField size="small" type="number" label="Qty" value={props.purchaseLines[index].quantity}
                  onChange={(e) => {
                    const next = [...props.purchaseLines!];
                    next[index] = { ...next[index], quantity: Number(e.target.value) };
                    props.onPurchaseChange?.(next);
                  }} />
                <TextField size="small" type="number" label="Price" value={props.purchaseLines[index].unitPrice}
                  onChange={(e) => {
                    const next = [...props.purchaseLines!];
                    next[index] = { ...next[index], unitPrice: Number(e.target.value) };
                    props.onPurchaseChange?.(next);
                  }} />
              </>
            )}
            {mode === 'receipt' && props.receiptLines && (
              <TextField size="small" type="number" label="Qty Received" value={props.receiptLines[index].quantity}
                onChange={(e) => {
                  const next = [...props.receiptLines!];
                  next[index] = { ...next[index], quantity: Number(e.target.value) };
                  props.onReceiptChange?.(next);
                }} />
            )}
            {mode === 'transfer' && props.transferLines && (
              <TextField size="small" type="number" label="Qty" value={props.transferLines[index].quantity}
                onChange={(e) => {
                  const next = [...props.transferLines!];
                  next[index] = { ...next[index], quantity: Number(e.target.value) };
                  props.onTransferChange?.(next);
                }} />
            )}
            {mode === 'adjustment' && props.adjustmentLines && (
              <TextField size="small" type="number" label="+/− Qty" value={props.adjustmentLines[index].quantityChange}
                helperText="Negative = write-off"
                onChange={(e) => {
                  const next = [...props.adjustmentLines!];
                  next[index] = { ...next[index], quantityChange: Number(e.target.value) };
                  props.onAdjustmentChange?.(next);
                }} />
            )}
            <IconButton color="error" onClick={() => removeLine(index)}><DeleteOutlinedIcon /></IconButton>
          </Box>
        ))}
        {(lines ?? []).length === 0 && (
          <Typography variant="body2" color="text.secondary">No lines — click Add Line</Typography>
        )}
      </Stack>
    </Box>
  );
}
