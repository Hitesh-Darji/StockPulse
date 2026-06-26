import { useEffect, useState } from 'react';
import { apiClient } from '../api/client';
import type { ProductItem, SupplierItem, WarehouseItem } from '../types/management';

export function useMasterLookups() {
  const [warehouses, setWarehouses] = useState<WarehouseItem[]>([]);
  const [products, setProducts] = useState<ProductItem[]>([]);
  const [suppliers, setSuppliers] = useState<SupplierItem[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    void Promise.all([
      apiClient.get('/warehouses?pageNumber=1&pageSize=200'),
      apiClient.get('/products?pageNumber=1&pageSize=200'),
      apiClient.get('/suppliers?pageNumber=1&pageSize=200'),
    ]).then(([w, p, s]) => {
      setWarehouses(w.data.data.items);
      setProducts(p.data.data.items);
      setSuppliers(s.data.data.items);
    }).finally(() => setLoading(false));
  }, []);

  return { warehouses, products, suppliers, loading };
}
