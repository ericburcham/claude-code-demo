import { useEffect, useState, useCallback } from 'react';
import { nominationsApi } from '../api/nominationsApi';
import type { NominationDto, CreateNominationCommand, ContractInfoDto } from '../types';
import StatusBadge from '../components/StatusBadge';
import Toast from '../components/Toast';
import styles from './Nominations.module.css';

export default function Nominations() {
  const [nominations, setNominations] = useState<NominationDto[]>([]);
  const [activeContracts, setActiveContracts] = useState<ContractInfoDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [showForm, setShowForm] = useState(false);
  const [toast, setToast] = useState<{ message: string; type: 'success' | 'error' | 'info' } | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const [form, setForm] = useState<CreateNominationCommand>({
    contractId: '',
    productCode: '',
    nominatedVolume: 0,
    unitOfMeasure: 'BBL',
    scheduledDeliveryDate: '',
  });

  const loadNominations = useCallback(async () => {
    try {
      const data = await nominationsApi.getNominations();
      setNominations(data);
    } catch {
      setToast({ message: 'Failed to load nominations', type: 'error' });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadNominations();
    nominationsApi.getActiveContracts().then(setActiveContracts).catch(() => {});
  }, [loadNominations]);

  const selectedContract = activeContracts.find(c => c.id === form.contractId);

  const handleContractChange = (contractId: string) => {
    const contract = activeContracts.find(c => c.id === contractId);
    setForm(f => ({
      ...f,
      contractId,
      productCode: contract?.productCode || '',
      unitOfMeasure: contract?.maxVolumeUnitOfMeasure || 'BBL',
    }));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    try {
      await nominationsApi.createNomination(form);
      setToast({ message: 'Nomination submitted — saga initiated', type: 'info' });
      setShowForm(false);
      setForm({
        contractId: '',
        productCode: '',
        nominatedVolume: 0,
        unitOfMeasure: 'BBL',
        scheduledDeliveryDate: '',
      });
      loadNominations();
    } catch {
      setToast({ message: 'Failed to create nomination', type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className={styles.page}>
      <div className={styles.header}>
        <div>
          <h1 className={styles.title}>Nominations</h1>
          <span className={styles.count}>{nominations.length} total</span>
        </div>
        <button className={styles.primaryBtn} onClick={() => setShowForm(true)}>
          + New Nomination
        </button>
      </div>

      {/* New Nomination Form */}
      {showForm && (
        <div className={styles.overlay} onClick={() => setShowForm(false)}>
          <div className={styles.modal} onClick={e => e.stopPropagation()}>
            <div className={styles.modalHeader}>
              <h2>New Nomination</h2>
              <button className={styles.closeBtn} onClick={() => setShowForm(false)}>✕</button>
            </div>
            <form onSubmit={handleSubmit} className={styles.form}>
              <div className={styles.formGrid}>
                <div className={styles.formGroup}>
                  <label>Contract</label>
                  <select
                    required
                    value={form.contractId}
                    onChange={e => handleContractChange(e.target.value)}
                  >
                    <option value="">Select active contract...</option>
                    {activeContracts.map(c => (
                      <option key={c.id} value={c.id}>
                        {c.contractNumber} — {c.productName}
                      </option>
                    ))}
                  </select>
                </div>
                <div className={styles.formGroup}>
                  <label>Product</label>
                  <input
                    type="text"
                    readOnly
                    value={selectedContract ? `${selectedContract.productName} (${selectedContract.productCode})` : ''}
                    placeholder="Auto-fills from contract"
                  />
                </div>
                <div className={styles.formGroup}>
                  <label>Volume</label>
                  <div className={styles.volumeInput}>
                    <input
                      type="number"
                      required
                      min="1"
                      max={selectedContract?.maxVolumeAmount}
                      value={form.nominatedVolume || ''}
                      onChange={e => setForm(f => ({ ...f, nominatedVolume: Number(e.target.value) }))}
                      placeholder="0"
                    />
                    <span className={styles.uom}>
                      {selectedContract?.maxVolumeUnitOfMeasure || form.unitOfMeasure}
                    </span>
                  </div>
                  {selectedContract && (
                    <span className={styles.hint}>
                      Max: {selectedContract.maxVolumeAmount.toLocaleString()} {selectedContract.maxVolumeUnitOfMeasure}
                    </span>
                  )}
                </div>
                <div className={styles.formGroup}>
                  <label>Scheduled Delivery Date</label>
                  <input
                    type="date"
                    required
                    value={form.scheduledDeliveryDate}
                    onChange={e => setForm(f => ({ ...f, scheduledDeliveryDate: e.target.value }))}
                  />
                </div>
              </div>
              <div className={styles.formActions}>
                <button type="button" className={styles.secondaryBtn} onClick={() => setShowForm(false)}>
                  Cancel
                </button>
                <button type="submit" className={styles.primaryBtn} disabled={submitting}>
                  {submitting ? 'Submitting...' : 'Submit Nomination'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Nominations Table */}
      {loading ? (
        <div className={styles.loading}>Loading nominations...</div>
      ) : nominations.length === 0 ? (
        <div className={styles.empty}>
          <div className={styles.emptyIcon}>▶</div>
          <p>No nominations yet</p>
          <button className={styles.primaryBtn} onClick={() => setShowForm(true)}>
            Submit your first nomination
          </button>
        </div>
      ) : (
        <div className={styles.tableWrapper}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>Nom #</th>
                <th>Contract</th>
                <th>Product</th>
                <th>Volume</th>
                <th>Status</th>
                <th>Scheduled</th>
              </tr>
            </thead>
            <tbody>
              {nominations.map(n => (
                <tr key={n.id}>
                  <td className={styles.nomNum}>{n.nominationNumber}</td>
                  <td>{n.contractNumber}</td>
                  <td>{n.productName}</td>
                  <td>{n.nominatedVolumeAmount.toLocaleString()} {n.nominatedVolumeUnitOfMeasure}</td>
                  <td><StatusBadge status={n.status} /></td>
                  <td>{new Date(n.scheduledDeliveryDate).toLocaleDateString()}</td>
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
