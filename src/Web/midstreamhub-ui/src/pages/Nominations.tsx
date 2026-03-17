import { useEffect, useState, useCallback } from 'react';
import { nominationsApi } from '../api/nominationsApi';
import { movementsApi } from '../api/movementsApi';
import type { NominationDto, CreateNominationCommand, ContractInfoDto, MovementDto, ConfirmMovementCommand } from '../types';
import StatusBadge from '../components/StatusBadge';
import Toast from '../components/Toast';
import styles from './Nominations.module.css';

const NOMINATION_COLORS: Record<string, string> = {
  Submitted: 'blue',
  Scheduled: 'purple',
  InProgress: 'orange',
  Completed: 'green',
  Rejected: 'red',
};

const MOVEMENT_COLORS: Record<string, string> = {
  Scheduled: 'blue',
  InTransit: 'purple',
  Delivered: 'orange',
  Confirmed: 'green',
  Rejected: 'red',
};

export default function Nominations() {
  const [nominations, setNominations] = useState<NominationDto[]>([]);
  const [activeContracts, setActiveContracts] = useState<ContractInfoDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [showForm, setShowForm] = useState(false);
  const [toast, setToast] = useState<{ message: string; type: 'success' | 'error' | 'info' } | null>(null);
  const [submitting, setSubmitting] = useState(false);

  // Drawer state
  const [selectedNomination, setSelectedNomination] = useState<NominationDto | null>(null);
  const [linkedMovement, setLinkedMovement] = useState<MovementDto | null>(null);
  const [loadingMovement, setLoadingMovement] = useState(false);
  const [showConfirmForm, setShowConfirmForm] = useState(false);
  const [showRejectForm, setShowRejectForm] = useState(false);
  const [rejectReason, setRejectReason] = useState('');
  const [confirmForm, setConfirmForm] = useState<ConfirmMovementCommand>({
    actualVolume: 0,
    measurementGravity: null,
    measurementTemperature: null,
  });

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

  useEffect(() => {
    const interval = setInterval(loadNominations, 5000);
    return () => clearInterval(interval);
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
      setToast({ message: 'Nomination submitted \u2014 saga initiated', type: 'info' });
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

  const openDrawer = async (nomination: NominationDto) => {
    setSelectedNomination(nomination);
    setShowConfirmForm(false);
    setShowRejectForm(false);
    setRejectReason('');
    setLinkedMovement(null);

    if (nomination.status !== 'Submitted' && nomination.status !== 'Rejected') {
      setLoadingMovement(true);
      try {
        const movements = await movementsApi.getMovements(undefined, nomination.id);
        setLinkedMovement(movements.length > 0 ? movements[0] : null);
      } catch {
        setLinkedMovement(null);
      } finally {
        setLoadingMovement(false);
      }
    }
  };

  const closeDrawer = () => {
    setSelectedNomination(null);
    setLinkedMovement(null);
    setShowConfirmForm(false);
    setShowRejectForm(false);
    setRejectReason('');
  };

  const handleReject = async () => {
    if (!selectedNomination || !rejectReason.trim()) return;
    setSubmitting(true);
    try {
      await nominationsApi.rejectNomination(selectedNomination.id, rejectReason.trim());
      setToast({ message: 'Nomination rejected', type: 'success' });
      closeDrawer();
      loadNominations();
    } catch {
      setToast({ message: 'Failed to reject nomination', type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleBeginTransit = async () => {
    if (!linkedMovement) return;
    setSubmitting(true);
    try {
      await movementsApi.beginTransit(linkedMovement.id);
      setToast({ message: 'Movement is now in transit', type: 'success' });
      closeDrawer();
      loadNominations();
    } catch {
      setToast({ message: 'Failed to begin transit', type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleDeliver = async () => {
    if (!linkedMovement) return;
    setSubmitting(true);
    try {
      await movementsApi.deliverMovement(linkedMovement.id);
      setToast({ message: 'Movement marked as delivered', type: 'success' });
      closeDrawer();
      loadNominations();
    } catch {
      setToast({ message: 'Failed to mark as delivered', type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const openConfirmForm = () => {
    if (!linkedMovement) return;
    setConfirmForm({
      actualVolume: linkedMovement.scheduledVolumeAmount,
      measurementGravity: null,
      measurementTemperature: null,
    });
    setShowConfirmForm(true);
  };

  const handleConfirmMovement = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!linkedMovement) return;
    setSubmitting(true);
    try {
      await movementsApi.confirmMovement(linkedMovement.id, confirmForm);
      setToast({ message: 'Movement confirmed \u2014 reconciliation initiated', type: 'success' });
      closeDrawer();
      loadNominations();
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
              <button className={styles.closeBtn} onClick={() => setShowForm(false)}>&#10005;</button>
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
                        {c.contractNumber} &mdash; {c.productName}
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
          <div className={styles.emptyIcon}>&#9654;</div>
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
                <tr key={n.id} onClick={() => openDrawer(n)} className={styles.clickableRow}>
                  <td className={styles.nomNum}>{n.nominationNumber}</td>
                  <td>{n.contractNumber}</td>
                  <td>{n.productName}</td>
                  <td>{n.nominatedVolumeAmount.toLocaleString()} {n.nominatedVolumeUnitOfMeasure}</td>
                  <td><StatusBadge status={n.status} colorOverrides={NOMINATION_COLORS} /></td>
                  <td>{new Date(n.scheduledDeliveryDate).toLocaleDateString()}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Detail Drawer */}
      {selectedNomination && (
        <div className={styles.drawerBackdrop} onClick={closeDrawer}>
          <div className={styles.drawer} onClick={e => e.stopPropagation()}>
            <div className={styles.drawerHeader}>
              <div className={styles.drawerHeaderLeft}>
                <h2>{selectedNomination.nominationNumber}</h2>
                <StatusBadge status={selectedNomination.status} colorOverrides={NOMINATION_COLORS} />
              </div>
              <button className={styles.closeBtn} onClick={closeDrawer}>&#10005;</button>
            </div>

            <div className={styles.drawerBody}>
              {/* Nomination Details */}
              <div className={styles.sectionLabel}>Nomination Details</div>
              <div className={styles.detailGrid}>
                <div className={styles.detailItem}>
                  <label>Contract</label>
                  <span>{selectedNomination.contractNumber}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Product</label>
                  <span>{selectedNomination.productName} ({selectedNomination.productCode})</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Volume</label>
                  <span>{selectedNomination.nominatedVolumeAmount.toLocaleString()} {selectedNomination.nominatedVolumeUnitOfMeasure}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Nomination Date</label>
                  <span>{new Date(selectedNomination.nominationDate).toLocaleDateString()}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Scheduled Delivery</label>
                  <span>{new Date(selectedNomination.scheduledDeliveryDate).toLocaleDateString()}</span>
                </div>
              </div>

              {/* Rejection Reason */}
              {selectedNomination.status === 'Rejected' && selectedNomination.rejectionReason && (
                <>
                  <div className={styles.sectionLabel}>Rejection</div>
                  <div className={styles.detailGrid}>
                    <div className={`${styles.detailItem} ${styles.detailItemFull}`}>
                      <label>Reason</label>
                      <span>{selectedNomination.rejectionReason}</span>
                    </div>
                  </div>
                </>
              )}

              {/* Workflow Status for Submitted */}
              {selectedNomination.status === 'Submitted' && (
                <div className={styles.workflowStatus}>
                  <div className={styles.workflowPulse} />
                  <span>Awaiting saga processing...</span>
                </div>
              )}

              {/* Linked Movement */}
              {loadingMovement && (
                <div className={styles.workflowStatus}>
                  <span>Loading linked movement...</span>
                </div>
              )}

              {linkedMovement && (
                <>
                  <div className={styles.sectionLabel}>Linked Movement</div>
                  <div className={styles.detailGrid}>
                    <div className={styles.detailItem}>
                      <label>Movement #</label>
                      <span>{linkedMovement.movementNumber}</span>
                    </div>
                    <div className={styles.detailItem}>
                      <label>Status</label>
                      <span><StatusBadge status={linkedMovement.status} colorOverrides={MOVEMENT_COLORS} /></span>
                    </div>
                    <div className={styles.detailItem}>
                      <label>Receipt Point</label>
                      <span>{linkedMovement.receiptPoint || '\u2014'}</span>
                    </div>
                    <div className={styles.detailItem}>
                      <label>Delivery Point</label>
                      <span>{linkedMovement.deliveryPoint || '\u2014'}</span>
                    </div>
                    <div className={styles.detailItem}>
                      <label>Scheduled Volume</label>
                      <span>{linkedMovement.scheduledVolumeAmount.toLocaleString()} {linkedMovement.scheduledVolumeUnitOfMeasure}</span>
                    </div>
                    <div className={styles.detailItem}>
                      <label>Actual Volume</label>
                      <span>
                        {linkedMovement.actualVolumeAmount != null
                          ? `${linkedMovement.actualVolumeAmount.toLocaleString()} ${linkedMovement.actualVolumeUnitOfMeasure}`
                          : '\u2014'}
                      </span>
                    </div>
                  </div>

                  {/* Movement Actions */}
                  {linkedMovement.status === 'Scheduled' && (
                    <div className={styles.drawerActions}>
                      <button className={styles.primaryBtn} disabled={submitting} onClick={handleBeginTransit}>
                        {submitting ? 'Updating...' : 'Begin Transit'}
                      </button>
                    </div>
                  )}

                  {linkedMovement.status === 'InTransit' && (
                    <div className={styles.drawerActions}>
                      <button className={styles.primaryBtn} disabled={submitting} onClick={handleDeliver}>
                        {submitting ? 'Updating...' : 'Mark Delivered'}
                      </button>
                    </div>
                  )}

                  {linkedMovement.status === 'Delivered' && !showConfirmForm && (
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
                      <form onSubmit={handleConfirmMovement} className={styles.form}>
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
                              <span className={styles.uom}>{linkedMovement.scheduledVolumeUnitOfMeasure}</span>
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
                </>
              )}

              {/* Reject Action */}
              {(selectedNomination.status === 'Submitted' || selectedNomination.status === 'Scheduled') && !showRejectForm && (
                <div className={styles.drawerActions}>
                  <button className={styles.dangerBtn} onClick={() => setShowRejectForm(true)}>
                    Reject Nomination
                  </button>
                </div>
              )}

              {/* Inline Reject Form */}
              {showRejectForm && (
                <div className={styles.confirmSection}>
                  <h3 className={styles.confirmTitle}>Reject Nomination</h3>
                  <div className={styles.formGroup}>
                    <label>Reason</label>
                    <textarea
                      className={styles.textarea}
                      required
                      maxLength={500}
                      rows={3}
                      value={rejectReason}
                      onChange={e => setRejectReason(e.target.value)}
                      placeholder="Enter rejection reason..."
                    />
                  </div>
                  <div className={styles.formActions}>
                    <button className={styles.secondaryBtn} onClick={() => { setShowRejectForm(false); setRejectReason(''); }}>
                      Cancel
                    </button>
                    <button className={styles.dangerBtn} disabled={submitting || !rejectReason.trim()} onClick={handleReject}>
                      {submitting ? 'Rejecting...' : 'Reject'}
                    </button>
                  </div>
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
