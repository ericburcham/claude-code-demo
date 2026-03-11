import { useEffect, useState, useCallback } from 'react';
import { contractsApi } from '../api/contractsApi';
import type { ContractDto, CounterpartyDto, ProductDto, CreateContractCommand } from '../types';
import StatusBadge from '../components/StatusBadge';
import Toast from '../components/Toast';
import styles from './Contracts.module.css';

export default function Contracts() {
  const [contracts, setContracts] = useState<ContractDto[]>([]);
  const [counterparties, setCounterparties] = useState<CounterpartyDto[]>([]);
  const [products, setProducts] = useState<ProductDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [showForm, setShowForm] = useState(false);
  const [selectedContract, setSelectedContract] = useState<ContractDto | null>(null);
  const [toast, setToast] = useState<{ message: string; type: 'success' | 'error' } | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const [form, setForm] = useState<CreateContractCommand>({
    contractNumber: '',
    counterpartyId: '',
    productCode: '',
    contractType: '',
    effectiveDate: '',
    expirationDate: '',
    maxVolume: 0,
    unitOfMeasure: 'BBL',
  });

  const loadContracts = useCallback(async () => {
    try {
      const data = await contractsApi.getContracts();
      setContracts(data);
    } catch {
      setToast({ message: 'Failed to load contracts', type: 'error' });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadContracts();
    contractsApi.getCounterparties().then(setCounterparties).catch(() => {});
    contractsApi.getProducts().then(setProducts).catch(() => {});
  }, [loadContracts]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      await contractsApi.createContract(form);
      setToast({ message: 'Contract created successfully', type: 'success' });
      setShowForm(false);
      setForm({
        contractNumber: '',
        counterpartyId: '',
        productCode: '',
        contractType: '',
        effectiveDate: '',
        expirationDate: '',
        maxVolume: 0,
        unitOfMeasure: 'BBL',
      });
      loadContracts();
    } catch {
      setToast({ message: 'Failed to create contract', type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleActivate = async (id: string) => {
    try {
      await contractsApi.activateContract(id);
      setToast({ message: 'Contract activated', type: 'success' });
      loadContracts();
      setSelectedContract(null);
    } catch {
      setToast({ message: 'Failed to activate contract', type: 'error' });
    }
  };

  const selectedProduct = products.find(p => p.code === form.productCode);

  return (
    <div className={styles.page}>
      <div className={styles.header}>
        <div>
          <h1 className={styles.title}>Contracts</h1>
          <span className={styles.count}>{contracts.length} total</span>
        </div>
        <button className={styles.primaryBtn} onClick={() => setShowForm(true)}>
          + New Contract
        </button>
      </div>

      {/* Contract Detail Modal */}
      {selectedContract && (
        <div className={styles.overlay} onClick={() => setSelectedContract(null)}>
          <div className={styles.modal} onClick={e => e.stopPropagation()}>
            <div className={styles.modalHeader}>
              <h2>{selectedContract.contractNumber}</h2>
              <button className={styles.closeBtn} onClick={() => setSelectedContract(null)}>✕</button>
            </div>
            <div className={styles.detailGrid}>
              <div className={styles.detailItem}>
                <label>Counterparty</label>
                <span>{selectedContract.counterpartyName}</span>
              </div>
              <div className={styles.detailItem}>
                <label>Product</label>
                <span>{selectedContract.productName} ({selectedContract.productCode})</span>
              </div>
              <div className={styles.detailItem}>
                <label>Type</label>
                <span>{selectedContract.contractType}</span>
              </div>
              <div className={styles.detailItem}>
                <label>Status</label>
                <StatusBadge status={selectedContract.status} />
              </div>
              <div className={styles.detailItem}>
                <label>Effective Date</label>
                <span>{new Date(selectedContract.effectiveDate).toLocaleDateString()}</span>
              </div>
              <div className={styles.detailItem}>
                <label>Expiration Date</label>
                <span>{new Date(selectedContract.expirationDate).toLocaleDateString()}</span>
              </div>
              <div className={styles.detailItem}>
                <label>Max Volume</label>
                <span>{selectedContract.maxVolumeAmount.toLocaleString()} {selectedContract.maxVolumeUnitOfMeasure}</span>
              </div>
            </div>
            {selectedContract.status === 'Draft' && (
              <div className={styles.modalActions}>
                <button
                  className={styles.primaryBtn}
                  onClick={() => handleActivate(selectedContract.id)}
                >
                  Activate Contract
                </button>
              </div>
            )}
          </div>
        </div>
      )}

      {/* New Contract Form */}
      {showForm && (
        <div className={styles.overlay} onClick={() => setShowForm(false)}>
          <div className={styles.modal} onClick={e => e.stopPropagation()}>
            <div className={styles.modalHeader}>
              <h2>New Contract</h2>
              <button className={styles.closeBtn} onClick={() => setShowForm(false)}>✕</button>
            </div>
            <form onSubmit={handleSubmit} className={styles.form}>
              <div className={styles.formGrid}>
                <div className={styles.formGroup}>
                  <label>Contract Number</label>
                  <input
                    type="text"
                    required
                    value={form.contractNumber}
                    onChange={e => setForm(f => ({ ...f, contractNumber: e.target.value }))}
                    placeholder="e.g. CNT-2026-001"
                  />
                </div>
                <div className={styles.formGroup}>
                  <label>Contract Type</label>
                  <select
                    required
                    value={form.contractType}
                    onChange={e => setForm(f => ({ ...f, contractType: e.target.value }))}
                  >
                    <option value="">Select type...</option>
                    <option value="Purchase">Purchase</option>
                    <option value="Sale">Sale</option>
                    <option value="Transportation">Transportation</option>
                    <option value="Processing">Processing</option>
                  </select>
                </div>
                <div className={styles.formGroup}>
                  <label>Counterparty</label>
                  <select
                    required
                    value={form.counterpartyId}
                    onChange={e => setForm(f => ({ ...f, counterpartyId: e.target.value }))}
                  >
                    <option value="">Select counterparty...</option>
                    {counterparties.map(cp => (
                      <option key={cp.id} value={cp.id}>{cp.name} ({cp.shortCode})</option>
                    ))}
                  </select>
                </div>
                <div className={styles.formGroup}>
                  <label>Product</label>
                  <select
                    required
                    value={form.productCode}
                    onChange={e => {
                      const prod = products.find(p => p.code === e.target.value);
                      setForm(f => ({
                        ...f,
                        productCode: e.target.value,
                        unitOfMeasure: prod?.defaultUnitOfMeasure || 'BBL',
                      }));
                    }}
                  >
                    <option value="">Select product...</option>
                    {products.map(p => (
                      <option key={p.id} value={p.code}>{p.name} ({p.code})</option>
                    ))}
                  </select>
                </div>
                <div className={styles.formGroup}>
                  <label>Effective Date</label>
                  <input
                    type="date"
                    required
                    value={form.effectiveDate}
                    onChange={e => setForm(f => ({ ...f, effectiveDate: e.target.value }))}
                  />
                </div>
                <div className={styles.formGroup}>
                  <label>Expiration Date</label>
                  <input
                    type="date"
                    required
                    value={form.expirationDate}
                    onChange={e => setForm(f => ({ ...f, expirationDate: e.target.value }))}
                  />
                </div>
                <div className={styles.formGroup}>
                  <label>Max Volume</label>
                  <div className={styles.volumeInput}>
                    <input
                      type="number"
                      required
                      min="1"
                      value={form.maxVolume || ''}
                      onChange={e => setForm(f => ({ ...f, maxVolume: Number(e.target.value) }))}
                      placeholder="0"
                    />
                    <span className={styles.uom}>
                      {selectedProduct?.defaultUnitOfMeasure || form.unitOfMeasure}
                    </span>
                  </div>
                </div>
              </div>
              <div className={styles.formActions}>
                <button type="button" className={styles.secondaryBtn} onClick={() => setShowForm(false)}>
                  Cancel
                </button>
                <button type="submit" className={styles.primaryBtn} disabled={submitting}>
                  {submitting ? 'Creating...' : 'Create Contract'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Contracts Table */}
      {loading ? (
        <div className={styles.loading}>Loading contracts...</div>
      ) : contracts.length === 0 ? (
        <div className={styles.empty}>
          <div className={styles.emptyIcon}>◆</div>
          <p>No contracts yet</p>
          <button className={styles.primaryBtn} onClick={() => setShowForm(true)}>
            Create your first contract
          </button>
        </div>
      ) : (
        <div className={styles.tableWrapper}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>Contract #</th>
                <th>Counterparty</th>
                <th>Product</th>
                <th>Type</th>
                <th>Status</th>
                <th>Effective</th>
                <th>Max Volume</th>
              </tr>
            </thead>
            <tbody>
              {contracts.map(c => (
                <tr key={c.id} onClick={() => setSelectedContract(c)} className={styles.clickableRow}>
                  <td className={styles.contractNum}>{c.contractNumber}</td>
                  <td>{c.counterpartyName}</td>
                  <td>{c.productName}</td>
                  <td>{c.contractType}</td>
                  <td><StatusBadge status={c.status} /></td>
                  <td>{new Date(c.effectiveDate).toLocaleDateString()}</td>
                  <td>{c.maxVolumeAmount.toLocaleString()} {c.maxVolumeUnitOfMeasure}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {toast && (
        <Toast
          message={toast.message}
          type={toast.type}
          onClose={() => setToast(null)}
        />
      )}
    </div>
  );
}
