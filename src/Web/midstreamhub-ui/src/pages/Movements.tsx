import { useEffect, useState, useCallback } from 'react';
import { movementsApi } from '../api/movementsApi';
import type { MovementDto, ConfirmMovementCommand } from '../types';
import StatusBadge from '../components/StatusBadge';
import Toast from '../components/Toast';
import styles from './Movements.module.css';

const MOVEMENT_COLORS: Record<string, string> = {
  Scheduled: 'blue',
  InTransit: 'purple',
  Delivered: 'orange',
  Confirmed: 'green',
  Rejected: 'red',
};

export default function Movements() {
  const [movements, setMovements] = useState<MovementDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedMovement, setSelectedMovement] = useState<MovementDto | null>(null);
  const [showConfirmForm, setShowConfirmForm] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [toast, setToast] = useState<{ message: string; type: 'success' | 'error' } | null>(null);
  const [confirmForm, setConfirmForm] = useState<ConfirmMovementCommand>({
    actualVolume: 0,
    measurementGravity: null,
    measurementTemperature: null,
  });

  const loadMovements = useCallback(async () => {
    try {
      const data = await movementsApi.getMovements();
      setMovements(data);
    } catch {
      setToast({ message: 'Failed to load movements', type: 'error' });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadMovements();
  }, [loadMovements]);

  useEffect(() => {
    const interval = setInterval(loadMovements, 5000);
    return () => clearInterval(interval);
  }, [loadMovements]);

  const closeDrawer = () => {
    setSelectedMovement(null);
    setShowConfirmForm(false);
  };

  const openConfirmForm = () => {
    if (!selectedMovement) return;
    setConfirmForm({
      actualVolume: selectedMovement.scheduledVolumeAmount,
      measurementGravity: null,
      measurementTemperature: null,
    });
    setShowConfirmForm(true);
  };

  const handleConfirm = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedMovement) return;
    setSubmitting(true);
    try {
      await movementsApi.confirmMovement(selectedMovement.id, confirmForm);
      setToast({ message: 'Movement confirmed \u2014 reconciliation initiated', type: 'success' });
      setShowConfirmForm(false);
      setSelectedMovement(null);
      loadMovements();
    } catch {
      setToast({ message: 'Failed to confirm movement', type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className={styles.page}>
      <div className={styles.header}>
        <div>
          <h1 className={styles.title}>Movements</h1>
          <span className={styles.count}>{movements.length} total</span>
        </div>
      </div>

      {/* Movements Table */}
      {loading ? (
        <div className={styles.loading}>Loading movements...</div>
      ) : movements.length === 0 ? (
        <div className={styles.empty}>
          <div className={styles.emptyIcon}>&#9671;</div>
          <p>No movements yet</p>
          <p style={{ fontSize: '13px' }}>Movements are created automatically when nominations are scheduled.</p>
        </div>
      ) : (
        <div className={styles.tableWrapper}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>Movement #</th>
                <th>Contract</th>
                <th>Product</th>
                <th>Scheduled Vol</th>
                <th>Actual Vol</th>
                <th>Status</th>
                <th>Scheduled Date</th>
                <th>Confirmed</th>
              </tr>
            </thead>
            <tbody>
              {movements.map(m => (
                <tr key={m.id} onClick={() => { setSelectedMovement(m); setShowConfirmForm(false); }} className={styles.clickableRow}>
                  <td className={styles.movementNum}>{m.movementNumber}</td>
                  <td>{m.contractNumber}</td>
                  <td>{m.productName}</td>
                  <td className={styles.volumeCell}>
                    {m.scheduledVolumeAmount.toLocaleString()} {m.scheduledVolumeUnitOfMeasure}
                  </td>
                  <td className={styles.volumeCell}>
                    {m.actualVolumeAmount != null
                      ? `${m.actualVolumeAmount.toLocaleString()} ${m.actualVolumeUnitOfMeasure}`
                      : '\u2014'}
                  </td>
                  <td><StatusBadge status={m.status} colorOverrides={MOVEMENT_COLORS} /></td>
                  <td>{new Date(m.scheduledDate).toLocaleDateString()}</td>
                  <td>{m.confirmedDate ? new Date(m.confirmedDate).toLocaleDateString() : '\u2014'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Detail Drawer */}
      {selectedMovement && (
        <div className={styles.drawerBackdrop} onClick={closeDrawer}>
          <div className={styles.drawer} onClick={e => e.stopPropagation()}>
            <div className={styles.drawerHeader}>
              <div className={styles.drawerHeaderLeft}>
                <h2>{selectedMovement.movementNumber}</h2>
                <StatusBadge status={selectedMovement.status} colorOverrides={MOVEMENT_COLORS} />
              </div>
              <button className={styles.closeBtn} onClick={closeDrawer}>&#10005;</button>
            </div>

            <div className={styles.drawerBody}>
              {/* Movement Details */}
              <div className={styles.sectionLabel}>Movement Details</div>
              <div className={styles.detailGrid}>
                <div className={styles.detailItem}>
                  <label>Contract</label>
                  <span>{selectedMovement.contractNumber}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Product</label>
                  <span>{selectedMovement.productName} ({selectedMovement.productCode})</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Receipt Point</label>
                  <span>{selectedMovement.receiptPoint || '\u2014'}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Delivery Point</label>
                  <span>{selectedMovement.deliveryPoint || '\u2014'}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Scheduled Volume</label>
                  <span>{selectedMovement.scheduledVolumeAmount.toLocaleString()} {selectedMovement.scheduledVolumeUnitOfMeasure}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Actual Volume</label>
                  <span>
                    {selectedMovement.actualVolumeAmount != null
                      ? `${selectedMovement.actualVolumeAmount.toLocaleString()} ${selectedMovement.actualVolumeUnitOfMeasure}`
                      : '\u2014'}
                  </span>
                </div>
                <div className={styles.detailItem}>
                  <label>Scheduled Date</label>
                  <span>{new Date(selectedMovement.scheduledDate).toLocaleDateString()}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Confirmed Date</label>
                  <span>{selectedMovement.confirmedDate ? new Date(selectedMovement.confirmedDate).toLocaleDateString() : '\u2014'}</span>
                </div>
              </div>

              {/* Measurement Data */}
              {(selectedMovement.measurementGravity != null || selectedMovement.measurementTemperature != null) && (
                <>
                  <div className={styles.sectionLabel}>Measurement Data</div>
                  <div className={styles.detailGrid}>
                    <div className={styles.detailItem}>
                      <label>Gravity</label>
                      <span>{selectedMovement.measurementGravity != null ? `${selectedMovement.measurementGravity} \u00B0API` : '\u2014'}</span>
                    </div>
                    <div className={styles.detailItem}>
                      <label>Temperature</label>
                      <span>{selectedMovement.measurementTemperature != null ? `${selectedMovement.measurementTemperature} \u00B0F` : '\u2014'}</span>
                    </div>
                  </div>
                </>
              )}

              {/* Rejection Reason */}
              {selectedMovement.status === 'Rejected' && selectedMovement.rejectionReason && (
                <>
                  <div className={styles.sectionLabel}>Rejection</div>
                  <div className={styles.detailGrid}>
                    <div className={`${styles.detailItem} ${styles.detailItemFull}`}>
                      <label>Reason</label>
                      <span>{selectedMovement.rejectionReason}</span>
                    </div>
                  </div>
                </>
              )}

              {/* Begin Transit Action */}
              {selectedMovement.status === 'Scheduled' && (
                <div className={styles.drawerActions}>
                  <button className={styles.primaryBtn} disabled={submitting} onClick={async () => {
                    setSubmitting(true);
                    try {
                      await movementsApi.beginTransit(selectedMovement.id);
                      setToast({ message: 'Movement is now in transit', type: 'success' });
                      closeDrawer();
                      loadMovements();
                    } catch {
                      setToast({ message: 'Failed to begin transit', type: 'error' });
                    } finally {
                      setSubmitting(false);
                    }
                  }}>
                    {submitting ? 'Updating...' : 'Begin Transit'}
                  </button>
                </div>
              )}

              {/* Mark Delivered Action */}
              {selectedMovement.status === 'InTransit' && (
                <div className={styles.drawerActions}>
                  <button className={styles.primaryBtn} disabled={submitting} onClick={async () => {
                    setSubmitting(true);
                    try {
                      await movementsApi.deliverMovement(selectedMovement.id);
                      setToast({ message: 'Movement marked as delivered', type: 'success' });
                      closeDrawer();
                      loadMovements();
                    } catch {
                      setToast({ message: 'Failed to mark as delivered', type: 'error' });
                    } finally {
                      setSubmitting(false);
                    }
                  }}>
                    {submitting ? 'Updating...' : 'Mark Delivered'}
                  </button>
                </div>
              )}

              {/* Confirm Action */}
              {selectedMovement.status === 'Delivered' && !showConfirmForm && (
                <div className={styles.drawerActions}>
                  <button className={styles.primaryBtn} onClick={openConfirmForm}>
                    Confirm Movement
                  </button>
                </div>
              )}

              {/* Inline Confirm Form */}
              {showConfirmForm && (
                <div className={styles.confirmSection}>
                  <h3 className={styles.confirmTitle}>Confirm Movement</h3>
                  <form onSubmit={handleConfirm} className={styles.form}>
                    <div className={styles.formGrid}>
                      <div className={`${styles.formGroup} ${styles.formGroupFull}`}>
                        <label>Actual Volume</label>
                        <div className={styles.volumeInput}>
                          <input
                            type="number"
                            required
                            min="0"
                            step="0.01"
                            value={confirmForm.actualVolume ?? ''}
                            onChange={e => setConfirmForm(f => ({ ...f, actualVolume: Number(e.target.value) }))}
                            placeholder="0"
                          />
                          <span className={styles.uom}>{selectedMovement.scheduledVolumeUnitOfMeasure}</span>
                        </div>
                      </div>
                      <div className={styles.formGroup}>
                        <label>Gravity (&deg;API)</label>
                        <input
                          type="number"
                          step="0.1"
                          value={confirmForm.measurementGravity ?? ''}
                          onChange={e => setConfirmForm(f => ({
                            ...f,
                            measurementGravity: e.target.value ? Number(e.target.value) : null,
                          }))}
                          placeholder="e.g. 45.2"
                        />
                      </div>
                      <div className={styles.formGroup}>
                        <label>Temperature (&deg;F)</label>
                        <input
                          type="number"
                          step="0.1"
                          value={confirmForm.measurementTemperature ?? ''}
                          onChange={e => setConfirmForm(f => ({
                            ...f,
                            measurementTemperature: e.target.value ? Number(e.target.value) : null,
                          }))}
                          placeholder="e.g. 60.0"
                        />
                      </div>
                    </div>
                    <div className={styles.formActions}>
                      <button type="button" className={styles.secondaryBtn} onClick={() => setShowConfirmForm(false)}>
                        Cancel
                      </button>
                      <button type="submit" className={styles.primaryBtn} disabled={submitting}>
                        {submitting ? 'Confirming...' : 'Confirm'}
                      </button>
                    </div>
                  </form>
                </div>
              )}
            </div>
          </div>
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
