import { z } from 'zod';

const requiredString = (label: string, max = 200) =>
  z.string().trim().min(1, `${label} is required`).max(max, `${label} is too long`);

const guidRequired = (label: string) =>
  z.string().trim().min(1, `${label} is required`).uuid(`${label} is invalid`);

export const categorySchema = z.object({
  name: requiredString('Name', 100),
  code: requiredString('Code', 20),
  description: z.string().max(500).optional().or(z.literal('')),
  isActive: z.boolean(),
});

export const supplierSchema = z.object({
  name: requiredString('Name', 100),
  code: requiredString('Code', 20),
  contactPerson: z.string().max(100).optional().or(z.literal('')),
  phone: z.string().max(30).optional().or(z.literal('')),
  email: z.string().trim().email('Enter a valid email').optional().or(z.literal('')),
  isActive: z.boolean(),
});

export const warehouseSchema = z.object({
  name: requiredString('Name', 100),
  code: requiredString('Code', 20),
  location: requiredString('Location', 200),
  isActive: z.boolean(),
});

export const productSchema = z.object({
  name: requiredString('Name', 150),
  sku: requiredString('SKU', 50),
  categoryPublicId: guidRequired('Category'),
  supplierPublicId: guidRequired('Supplier'),
  unitPrice: z.number({ error: 'Unit price is required' }).min(0, 'Unit price cannot be negative'),
  reorderLevel: z.number().min(0, 'Reorder level cannot be negative'),
  imageUrl: z.string().optional().or(z.literal('')),
  isActive: z.boolean(),
});

export const inventoryCreateSchema = z.object({
  warehousePublicId: guidRequired('Warehouse'),
  productPublicId: guidRequired('Product'),
  quantityOnHand: z.number().min(0, 'Quantity cannot be negative'),
});

export const inventoryUpdateSchema = z.object({
  quantityOnHand: z.number().min(0, 'Quantity cannot be negative'),
});

export const purchaseOrderSchema = z.object({
  supplierPublicId: guidRequired('Supplier'),
  warehousePublicId: guidRequired('Warehouse'),
});

export const goodsReceiptSchema = z.object({
  warehousePublicId: guidRequired('Warehouse'),
  purchaseOrderPublicId: z.string().optional().or(z.literal('')),
});

export const stockTransferSchema = z.object({
  fromWarehousePublicId: guidRequired('Source warehouse'),
  toWarehousePublicId: guidRequired('Destination warehouse'),
}).refine((d) => d.fromWarehousePublicId !== d.toWarehousePublicId, {
  message: 'Source and destination must be different',
  path: ['toWarehousePublicId'],
});

export const stockAdjustmentSchema = z.object({
  warehousePublicId: guidRequired('Warehouse'),
  reason: requiredString('Reason', 200),
});

export const permissionSchema = z.object({
  module: requiredString('Module', 50),
  action: requiredString('Action', 50),
});

export const roleSchema = z.object({
  name: requiredString('Role name', 50),
  description: z.string().max(200).optional().or(z.literal('')),
});

export const createUserSchema = z.object({
  userName: requiredString('Username', 50),
  email: z.string().trim().min(1, 'Email is required').email('Enter a valid email'),
  password: z.string().min(8, 'Password must be at least 8 characters'),
  firstName: requiredString('First name', 50),
  lastName: requiredString('Last name', 50),
  phone: z.string().max(30).optional().or(z.literal('')),
  rolePublicIds: z.array(z.string()).min(1, 'Select at least one role'),
});

export const updateUserSchema = z.object({
  email: z.string().trim().min(1, 'Email is required').email('Enter a valid email'),
  firstName: requiredString('First name', 50),
  lastName: requiredString('Last name', 50),
  phone: z.string().max(30).optional().or(z.literal('')),
  isActive: z.boolean(),
  rolePublicIds: z.array(z.string()).min(1, 'Select at least one role'),
});

export type PoLineInput = { productPublicId: string; quantity: number; unitPrice: number };
export type SimpleLineInput = { productPublicId: string; quantity: number };
export type AdjustmentLineInput = { productPublicId: string; quantityChange: number };

export function validatePurchaseLines(lines: PoLineInput[]): string | null {
  if (!lines.length) return 'Add at least one line item';
  const seen = new Set<string>();
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];
    if (!line.productPublicId) return `Line ${i + 1}: select a product`;
    if (seen.has(line.productPublicId)) return `Line ${i + 1}: duplicate product — combine quantities into one line`;
    seen.add(line.productPublicId);
    if (!line.quantity || line.quantity <= 0) return `Line ${i + 1}: quantity must be greater than 0`;
    if (line.unitPrice < 0) return `Line ${i + 1}: unit price cannot be negative`;
  }
  return null;
}

export function validateReceiptLines(lines: SimpleLineInput[]): string | null {
  if (!lines.length) return 'Add at least one line item';
  const seen = new Set<string>();
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];
    if (!line.productPublicId) return `Line ${i + 1}: select a product`;
    if (seen.has(line.productPublicId)) return `Line ${i + 1}: duplicate product — combine quantities into one line`;
    seen.add(line.productPublicId);
    if (!line.quantity || line.quantity <= 0) return `Line ${i + 1}: quantity must be greater than 0`;
  }
  return null;
}

export function validateTransferLines(lines: SimpleLineInput[]): string | null {
  return validateReceiptLines(lines);
}

export function validateAdjustmentLines(lines: AdjustmentLineInput[]): string | null {
  if (!lines.length) return 'Add at least one line item';
  const seen = new Set<string>();
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];
    if (!line.productPublicId) return `Line ${i + 1}: select a product`;
    if (seen.has(line.productPublicId)) return `Line ${i + 1}: duplicate product — combine adjustments into one line`;
    seen.add(line.productPublicId);
    if (!line.quantityChange || line.quantityChange === 0) return `Line ${i + 1}: quantity change cannot be zero`;
  }
  return null;
}
