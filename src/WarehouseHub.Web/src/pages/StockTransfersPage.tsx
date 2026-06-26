import { Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack } from '@mui/material';

import SwapHorizOutlinedIcon from '@mui/icons-material/SwapHorizOutlined';

import ThumbUpOutlinedIcon from '@mui/icons-material/ThumbUpOutlined';

import BlockOutlinedIcon from '@mui/icons-material/BlockOutlined';

import { useMemo, useState } from 'react';

import { apiClient } from '../api/client';

import { ConfirmDialog } from '../components/ui/ConfirmDialog';

import { DataGridPanel, type GridColumn } from '../components/ui/DataGridPanel';

import { DocumentLinesEditor, type TransferLine } from '../components/ui/DocumentLinesEditor';

import { FormValidationAlert } from '../components/ui/FormValidationAlert';

import { SelectField } from '../components/ui/SelectField';

import { StatusChip } from '../components/ui/StatusChip';

import { WorkflowBanner } from '../components/ui/WorkflowBanner';

import { useAuth } from '../context/AuthContext';

import { useSnackbar } from '../context/SnackbarContext';

import { useMasterLookups } from '../hooks/useMasterLookups';

import { useZodForm } from '../hooks/useZodForm';

import { usePagedList } from '../hooks/usePagedList';

import type { StockTransferItem } from '../types/management';

import { getApiErrorMessage } from '../utils/apiError';

import { exportToCsv } from '../utils/exportCsv';

import { auditColumns } from '../utils/gridColumns';

import { stockTransferSchema, validateTransferLines } from '../validation/schemas';



export function StockTransfersPage() {

  const { showSuccess, showError } = useSnackbar();

  const { hasPermission } = useAuth();

  const { warehouses, products } = useMasterLookups();

  const [search, setSearch] = useState('');

  const [selectedId, setSelectedId] = useState<string | null>(null);

  const [open, setOpen] = useState(false);

  const [confirmOpen, setConfirmOpen] = useState(false);

  const [rejectOpen, setRejectOpen] = useState(false);

  const [lines, setLines] = useState<TransferLine[]>([]);

  const [lineError, setLineError] = useState<string | null>(null);

  const form = useZodForm(stockTransferSchema, { fromWarehousePublicId: '', toWarehousePublicId: '' });

  const { items, error, loading, reload, page, setPage, pageSize, setPageSize, totalCount } = usePagedList<StockTransferItem>('/stock-transfers', search);



  const selected = useMemo(() => items.find((x) => x.publicId === selectedId) ?? null, [items, selectedId]);

  const isPending = selected?.status === 'Pending';

  const isApproved = selected?.status === 'Approved';



  const columns: GridColumn<StockTransferItem>[] = [

    { id: 'transferNumber', label: 'Transfer #' },

    { id: 'fromWarehouse', label: 'From' },

    { id: 'toWarehouse', label: 'To' },

    { id: 'status', label: 'Status', render: (r) => <StatusChip label={r.status} /> },

    { id: 'requestDate', label: 'Date', render: (r) => new Date(r.requestDate).toLocaleDateString() },

    { id: 'lineCount', label: 'Lines', align: 'right' },

    ...auditColumns<StockTransferItem>(),

  ];



  const openCreate = () => {

    form.reset({ fromWarehousePublicId: '', toWarehousePublicId: '' });

    setLines([]);

    setLineError(null);

    form.setSubmitted(false);

    setOpen(true);

  };



  const save = async () => {

    form.setSubmitted(true);

    const linesErr = validateTransferLines(lines);

    setLineError(linesErr);

    if (!form.validate() || linesErr) return;

    try {

      await apiClient.post('/stock-transfers', {

        fromWarehousePublicId: form.values.fromWarehousePublicId,

        toWarehousePublicId: form.values.toWarehousePublicId,

        lines,

      });

      showSuccess('Transfer request created — awaiting supervisor approval.');

      setOpen(false);

      void reload();

    } catch (err) {

      showError(getApiErrorMessage(err));

    }

  };



  const approve = async () => {

    if (!selectedId) return;

    try {

      await apiClient.post(`/stock-transfers/${selectedId}/approve`);

      showSuccess('Transfer approved — stock availability confirmed at source.');

      void reload();

    } catch (err) {

      showError(getApiErrorMessage(err));

    }

  };



  const complete = async () => {

    if (!selectedId) return;

    try {

      await apiClient.post(`/stock-transfers/${selectedId}/complete`);

      showSuccess('Transfer completed — stock deducted from source and added to destination.');

      setSelectedId(null);

      void reload();

    } catch (err) {

      showError(getApiErrorMessage(err));

    }

  };



  const reject = async () => {

    if (!selectedId) return;

    try {

      await apiClient.post(`/stock-transfers/${selectedId}/reject`);

      showSuccess('Transfer rejected.');

      setSelectedId(null);

      setRejectOpen(false);

      void reload();

    } catch (err) {

      showError(getApiErrorMessage(err));

      setRejectOpen(false);

    }

  };



  const remove = async () => {

    if (!selectedId) return;

    try {

      await apiClient.delete(`/stock-transfers/${selectedId}`);

      showSuccess('Transfer cancelled.');

      setSelectedId(null);

      setConfirmOpen(false);

      void reload();

    } catch (err) {

      showError(getApiErrorMessage(err));

      setConfirmOpen(false);

    }

  };



  return (

    <>

      <WorkflowBanner

        title="Inter-location transfer workflow"

        steps={[

          'Planner creates a transfer request (source → destination) with SKU quantities.',

          'Supervisor approves — system verifies sufficient stock at the source warehouse.',

          'Warehouse team completes the transfer to physically move stock and update balances.',

        ]}

      />

      <DataGridPanel

        title="Stock Transfers"

        subtitle="Pending → Approved → Completed movement between locations"

        columns={columns}

        rows={items}

        loading={loading}

        error={error}

        search={search}

        onSearchChange={setSearch}

        selectedId={selectedId}

        onSelect={setSelectedId}

        onAdd={hasPermission('Transfer.Create') ? openCreate : undefined}

        onDelete={hasPermission('Transfer.Delete') && isPending ? () => setConfirmOpen(true) : undefined}

        onExport={() => exportToCsv('stock-transfers', columns, items)}

        addLabel="Create Transfer"

        page={page}

        pageSize={pageSize}

        totalCount={totalCount}

        onPageChange={setPage}

        onPageSizeChange={setPageSize}

        extraActions={

          <>

            {selected && isPending && hasPermission('Transfer.Approve') && (

              <>

                <Button variant="outlined" color="warning" startIcon={<BlockOutlinedIcon />} onClick={() => setRejectOpen(true)}>

                  Reject

                </Button>

                <Button variant="contained" color="info" startIcon={<ThumbUpOutlinedIcon />} onClick={() => void approve()}>

                  Approve Transfer

                </Button>

              </>

            )}

            {selected && isApproved && hasPermission('Transfer.Approve') && (

              <Button variant="contained" color="success" startIcon={<SwapHorizOutlinedIcon />} onClick={() => void complete()}>

                Complete Transfer

              </Button>

            )}

          </>

        }

      />

      <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth="md">

        <DialogTitle>Create Stock Transfer</DialogTitle>

        <DialogContent>

          <Stack spacing={2} sx={{ mt: 1 }}>

            <FormValidationAlert show={form.submitted && (Object.keys(form.errors).length > 0 || Boolean(lineError))} />

            <SelectField label="From Warehouse (source)" required value={form.values.fromWarehousePublicId}

              onChange={(v) => form.setField('fromWarehousePublicId', v)}

              options={warehouses.map((w) => ({ value: w.publicId, label: w.name }))}

              error={form.hasError('fromWarehousePublicId')} helperText={form.fieldError('fromWarehousePublicId')} />

            <SelectField label="To Warehouse (destination)" required value={form.values.toWarehousePublicId}

              onChange={(v) => form.setField('toWarehousePublicId', v)}

              options={warehouses.map((w) => ({ value: w.publicId, label: w.name }))}

              error={form.hasError('toWarehousePublicId')} helperText={form.fieldError('toWarehousePublicId')} />

            <DocumentLinesEditor mode="transfer" products={products} transferLines={lines} onTransferChange={setLines} lineError={lineError} />

          </Stack>

        </DialogContent>

        <DialogActions>

          <Button onClick={() => setOpen(false)}>Cancel</Button>

          <Button variant="contained" onClick={() => void save()}>Submit Request</Button>

        </DialogActions>

      </Dialog>

      <ConfirmDialog open={confirmOpen} title="Cancel Transfer" message="Delete this pending transfer request?" onCancel={() => setConfirmOpen(false)} onConfirm={() => void remove()} />

      <ConfirmDialog open={rejectOpen} title="Reject Transfer" message="Reject this transfer request? It will be marked as cancelled." onCancel={() => setRejectOpen(false)} onConfirm={() => void reject()} />

    </>

  );

}


