import { useEffect, useState, useCallback } from 'react';
import { accountingApi } from '../api/accountingApi';
import type { BalancePeriodDto } from '../types';
import StatusBadge from '../components/StatusBadge';
import styles from './Accounting.module.css';

const ACCOUNTING_COLORS: Record<string, string> = {
  Pending: 'blue',
  Reconciled: 'green',
  AdjustmentRequired: 'orange',
  Adjusted: 'purple',
};

function getVarianceColor(percent: number): string {
  const abs = Math.abs(percent);
  if (abs < 1) return styles.varianceGreen;
  if (abs <= 2) return styles.varianceYellow;
  return styles.varianceRed;
}

export default function Accounting() {
  const [balancePeriods, setBalancePeriods] = useState<BalancePeriodDto[]>([]);
  const [selectedPeriod, setSelectedPeriod] = useState<BalancePeriodDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    try {
      const data = await accountingApi.getBalancePeriods();
      setBalancePeriods(data);
      setError(null);
    } catch {
      setError('Failed to load balance periods');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  useEffect(() => {
    const interval = setInterval(loadData, 5000);
    return () => clearInterval(interval);
  }, [loadData]);

  const closeDrawer = () => {
    setSelectedPeriod(null);
  };

  return (
    <div className={styles.page}>
      <div className={styles.header}>
        <div>
          <h1 className={styles.title}>Accounting</h1>
          <span className={styles.count}>{balancePeriods.length} balance periods</span>
        </div>
      </div>

      {loading ? (
        <div className={styles.loading}>Loading balance periods...</div>
      ) : error ? (
        <div className={styles.empty}>
          <p>{error}</p>
        </div>
      ) : balancePeriods.length === 0 ? (
        <div className={styles.empty}>
          <div className={styles.emptyIcon}>&#9635;</div>
          <p>No balance periods yet</p>
          <p style={{ fontSize: '13px' }}>Balance periods are created automatically when movements are confirmed.</p>
        </div>
      ) : (
        <div className={styles.tableWrapper}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>Period</th>
                <th>Nomination #</th>
                <th>Planned Vol</th>
                <th>Actual Vol</th>
                <th>Variance</th>
                <th>Variance %</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              {balancePeriods.map(bp => (
                <tr key={bp.id} onClick={() => setSelectedPeriod(bp)} className={styles.clickableRow}>
                  <td className={styles.periodCell}>
                    {new Date(bp.periodStart).toLocaleDateString()} &ndash; {new Date(bp.periodEnd).toLocaleDateString()}
                  </td>
                  <td>{bp.nominationNumber}</td>
                  <td className={styles.volumeCell}>
                    {bp.plannedVolumeAmount.toLocaleString()} {bp.unitOfMeasure}
                  </td>
                  <td className={styles.volumeCell}>
                    {bp.actualVolumeAmount.toLocaleString()} {bp.unitOfMeasure}
                  </td>
                  <td className={`${styles.volumeCell} ${getVarianceColor(bp.variancePercent)}`}>
                    {bp.variance.toLocaleString()} {bp.unitOfMeasure}
                  </td>
                  <td className={getVarianceColor(bp.variancePercent)}>
                    {bp.variancePercent.toFixed(1)}%
                  </td>
                  <td><StatusBadge status={bp.status} colorOverrides={ACCOUNTING_COLORS} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {/* Detail Drawer */}
      {selectedPeriod && (
        <div className={styles.drawerBackdrop} onClick={closeDrawer}>
          <div className={styles.drawer} onClick={e => e.stopPropagation()}>
            <div className={styles.drawerHeader}>
              <div className={styles.drawerHeaderLeft}>
                <h2>Balance Period</h2>
                <StatusBadge status={selectedPeriod.status} colorOverrides={ACCOUNTING_COLORS} />
              </div>
              <button className={styles.closeBtn} onClick={closeDrawer}>&#10005;</button>
            </div>

            <div className={styles.drawerBody}>
              <div className={styles.sectionLabel}>Period Details</div>
              <div className={styles.detailGrid}>
                <div className={styles.detailItem}>
                  <label>Period Start</label>
                  <span>{new Date(selectedPeriod.periodStart).toLocaleDateString()}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Period End</label>
                  <span>{new Date(selectedPeriod.periodEnd).toLocaleDateString()}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Nomination #</label>
                  <span>{selectedPeriod.nominationNumber}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Movement ID</label>
                  <span style={{ fontSize: '12px', fontFamily: 'monospace' }}>{selectedPeriod.movementId}</span>
                </div>
              </div>

              <div className={styles.sectionLabel}>Volumes</div>
              <div className={styles.detailGrid}>
                <div className={styles.detailItem}>
                  <label>Planned Volume</label>
                  <span>{selectedPeriod.plannedVolumeAmount.toLocaleString()} {selectedPeriod.unitOfMeasure}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Actual Volume</label>
                  <span>{selectedPeriod.actualVolumeAmount.toLocaleString()} {selectedPeriod.unitOfMeasure}</span>
                </div>
                <div className={styles.detailItem}>
                  <label>Variance</label>
                  <span className={getVarianceColor(selectedPeriod.variancePercent)}>
                    {selectedPeriod.variance.toLocaleString()} {selectedPeriod.unitOfMeasure}
                  </span>
                </div>
                <div className={styles.detailItem}>
                  <label>Variance %</label>
                  <span className={getVarianceColor(selectedPeriod.variancePercent)}>
                    {selectedPeriod.variancePercent.toFixed(1)}%
                  </span>
                </div>
              </div>

              {/* Adjustment Section */}
              {(selectedPeriod.status === 'AdjustmentRequired' || selectedPeriod.status === 'Adjusted') && (
                <div className={styles.adjustmentSection}>
                  <h3 className={styles.adjustmentTitle}>Adjustment</h3>
                  <div className={styles.detailGrid}>
                    <div className={styles.detailItem}>
                      <label>Adjustment Volume</label>
                      <span>
                        {selectedPeriod.adjustmentVolumeAmount != null
                          ? `${selectedPeriod.adjustmentVolumeAmount.toLocaleString()} ${selectedPeriod.unitOfMeasure}`
                          : '\u2014'}
                      </span>
                    </div>
                    <div className={`${styles.detailItem} ${styles.detailItemFull}`}>
                      <label>Reason</label>
                      <span>{selectedPeriod.adjustmentReason ?? '\u2014'}</span>
                    </div>
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
