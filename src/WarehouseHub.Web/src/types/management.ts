export type RoleItem = {
  publicId: string;
  name: string;
  description: string;
  isEnabled: boolean;
  createdDate?: string;
  createdBy?: string;
};

export type UserItem = {
  publicId: string;
  userName: string;
  email: string;
  firstName?: string;
  lastName?: string;
  isActive: boolean;
  isLocked: boolean;
  roles?: string[];
  createdDate?: string;
  createdBy?: string;
};

export type PermissionItem = {
  publicId: string;
  module: string;
  action: string;
  code: string;
  createdDate?: string;
  createdBy?: string;
};

export type WarehouseItem = {
  publicId: string;
  name: string;
  code: string;
  location: string;
  isActive: boolean;
  createdDate?: string;
  createdBy?: string;
};

export type CategoryItem = {
  publicId: string;
  name: string;
  code: string;
  description: string;
  isActive: boolean;
  createdDate?: string;
  createdBy?: string;
};

export type SupplierItem = {
  publicId: string;
  name: string;
  code: string;
  contactPerson: string;
  phone: string;
  email: string;
  isActive: boolean;
  createdDate?: string;
  createdBy?: string;
};

export type ProductItem = {
  publicId: string;
  name: string;
  sku: string;
  categoryName: string;
  supplierName: string;
  unitPrice: number;
  reorderLevel: number;
  isActive: boolean;
  createdDate?: string;
  createdBy?: string;
};

export type PagedResult<T> = {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
};

export type InventoryItem = {
  publicId: string;
  warehouseName: string;
  productName: string;
  productSku: string;
  quantityOnHand: number;
  reorderLevel: number;
  isLowStock: boolean;
  createdDate?: string;
  createdBy?: string;
};

export type PurchaseOrderItem = {
  publicId: string;
  orderNumber: string;
  supplierName: string;
  warehouseName: string;
  status: string;
  orderDate: string;
  totalAmount: number;
  lineCount: number;
  createdDate?: string;
  createdBy?: string;
};

export type GoodsReceiptItem = {
  publicId: string;
  receiptNumber: string;
  warehouseName: string;
  status: string;
  receivedDate: string;
  lineCount: number;
  createdDate?: string;
  createdBy?: string;
};

export type StockTransferItem = {
  publicId: string;
  transferNumber: string;
  fromWarehouse: string;
  toWarehouse: string;
  status: string;
  requestDate: string;
  lineCount: number;
  createdDate?: string;
  createdBy?: string;
};

export type StockAdjustmentItem = {
  publicId: string;
  adjustmentNumber: string;
  warehouseName: string;
  reason: string;
  status: string;
  adjustmentDate: string;
  lineCount: number;
  createdDate?: string;
  createdBy?: string;
};

export type AuditLogItem = {
  publicId: string;
  userName: string;
  module: string;
  action: string;
  oldValue?: string;
  newValue?: string;
  ipAddress?: string;
  browser?: string;
  correlationId: string;
  createdDate: string;
  createdBy?: string;
};

export type SettingItem = {
  publicId: string;
  key: string;
  value: string;
  category: string;
  description: string;
};

export type NotificationItem = {
  publicId: string;
  title: string;
  message: string;
  module: string;
  isRead: boolean;
  createdDate: string;
  readDate?: string;
  createdBy?: string;
};

export type ProfileData = {
  publicId: string;
  userName: string;
  email: string;
  firstName: string;
  lastName: string;
  phone: string;
  isActive: boolean;
  roles: string[];
};
