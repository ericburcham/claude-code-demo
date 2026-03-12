import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { contractsApi } from '../api/contractsApi';
import { nominationsApi } from '../api/nominationsApi';
import { movementsApi } from '../api/movementsApi';
import { accountingApi } from '../api/accountingApi';
import type { ContractDto, NominationDto, MovementDto, BalancePeriodDto } from '../types';
import StatusBadge from '../components/StatusBadge';
import styles from './Dashboard.module.css';

const MOVEMENT_COLORS: Record<string, string> = {
  Scheduled: 'blue',
  InTransit: 'purple',
  Delivered: 'orange',
  Confirmed: 'green',
  Rejected: 'red',
};

const ACCOUNTING_COLORS: Record<string, string> = {
  Pending: 'blue',
  Reconciled: 'green',
  AdjustmentRequired: 'orange',
  Adjusted: 'purple',
};

interface PipelineStage {
  name: string;
  path: string;
  count: number;
  icon: string;
  color: string;
}

export default function Dashboard() {
  const navigate = useNavigate();
  const [contracts, setContracts] = useState<ContractDto[]>([]);
  const [nominations, setNominations] = useState<NominationDto[]>([]);
  const [movements, setMovements] = useState<MovementDto[]>([]);
  const [balancePeriods, setBalancePeriods] = useState<BalancePeriodDto[]>([]);
  const [loading, setLoading] = useState(true);

  const loadData = useCallback(() => {
    return Promise.all([
      contractsApi.getContracts().catch(() => [] as ContractDto[]),
      nominationsApi.getNominations().catch(() => [] as NominationDto[]),
      movementsApi.getMovements().catch(() => [] as MovementDto[]),
      accountingApi.getBalancePeriods().catch(() => [] as BalancePeriodDto[]),
    ]).then(([c, n, m, a]) => {
      setContracts(c);
      setNominations(n);
      setMovements(m);
      setBalancePeriods(a);
    });
  }, []);

  useEffect(() => {
    loadData().then(() => setLoading(false));
  }, [loadData]);

  useEffect(() => {
    const interval = setInterval(loadData, 5000);
    return () => clearInterval(interval);
  }, [loadData]);

  const stages: PipelineStage[] = [
    { name: 'Contracts', path: '/contracts', count: contracts.length, icon: '◆', color: 'var(--blue-500)' },
    { name: 'Nominations', path: '/nominations', count: nominations.length, icon: '▶', color: 'var(--purple-500)' },
    { name: 'Movements', path: '/movements', count: movements.length, icon: '◇', color: 'var(--orange-500)' },
    { name: 'Accounting', path: '/accounting', count: balancePeriods.length, icon: '▣', color: 'var(--green-500)' },
  ];

  // Combine recent items into an activity feed
  const recentActivity = [
    ...contracts.map(c => ({
      type: 'Contract' as const,
      label: `${c.contractNumber} — ${c.counterpartyName}`,
      status: c.status,
      date: c.effectiveDate,
    })),
    ...nominations.map(n => ({
      type: 'Nomination' as const,
      label: `${n.nominationNumber} — ${n.productName}`,
      status: n.status,
      date: n.nominationDate,
    })),
    ...movements.map(m => ({
      type: 'Movement' as const,
      label: `${m.movementNumber} — ${m.productName}`,
      status: m.status,
      date: m.scheduledDate,
    })),
    ...balancePeriods.map(bp => ({
      type: 'Accounting' as const,
      label: `${bp.nominationNumber} — ${bp.variancePercent.toFixed(1)}% variance`,
      status: bp.status,
      date: bp.periodEnd,
    })),
  ]
    .sort((a, b) => new Date(b.date).getTime() - new Date(a.date).getTime())
    .slice(0, 10);

  return (
    <div className={styles.dashboard}>
      <div className={styles.header}>
        <h1 className={styles.title}>MidstreamHub</h1>
        <span className={styles.subtitle}>NGL Operations Dashboard</span>
      </div>

      {/* Pipeline Visualization */}
      <div className={styles.pipeline}>
        <h2 className={styles.sectionTitle}>Operations Pipeline</h2>
        <div className={styles.pipelineFlow}>
          {stages.map((stage, i) => (
            <div key={stage.name} className={styles.stageWrapper}>
              <button
                className={styles.stage}
                onClick={() => navigate(stage.path)}
                style={{ '--stage-color': stage.color } as React.CSSProperties}
              >
                <div className={styles.stageIcon}>{stage.icon}</div>
                <div className={styles.stageName}>{stage.name}</div>
                <div className={styles.stageCount}>
                  {loading ? '—' : stage.count}
                </div>
              </button>
              {i < stages.length - 1 && (
                <div className={styles.connector}>
                  <div className={styles.connectorLine} />
                  <div className={styles.connectorArrow}>›</div>
                </div>
              )}
            </div>
          ))}
        </div>
      </div>

      {/* Stats Cards */}
      <div className={styles.stats}>
        <div className={styles.statCard}>
          <div className={styles.statLabel}>Active Contracts</div>
          <div className={styles.statValue}>
            {loading ? '—' : contracts.filter(c => c.status === 'Active').length}
          </div>
        </div>
        <div className={styles.statCard}>
          <div className={styles.statLabel}>Pending Nominations</div>
          <div className={styles.statValue}>
            {loading ? '—' : nominations.filter(n => n.status === 'Submitted' || n.status === 'Scheduled').length}
          </div>
        </div>
        <div className={styles.statCard}>
          <div className={styles.statLabel}>In Progress</div>
          <div className={styles.statValue}>
            {loading ? '—' : nominations.filter(n => n.status === 'InProgress').length}
          </div>
        </div>
        <div className={styles.statCard}>
          <div className={styles.statLabel}>Completed Today</div>
          <div className={styles.statValue}>
            {loading ? '—' : nominations.filter(n => n.status === 'Completed').length}
          </div>
        </div>
        <div className={styles.statCard}>
          <div className={styles.statLabel}>Total Volume Moved</div>
          <div className={styles.statValue}>
            {loading ? '—' : movements
              .filter(m => m.status === 'Confirmed')
              .reduce((sum, m) => sum + (m.actualVolumeAmount ?? 0), 0)
              .toLocaleString()}
          </div>
        </div>
        <div className={styles.statCard}>
          <div className={styles.statLabel}>Avg Variance %</div>
          <div className={styles.statValue}>
            {loading ? '—' : balancePeriods.length > 0
              ? (balancePeriods.reduce((sum, bp) => sum + Math.abs(bp.variancePercent), 0) / balancePeriods.length).toFixed(1) + '%'
              : '—'}
          </div>
        </div>
      </div>

      {/* Recent Activity */}
      <div className={styles.activity}>
        <h2 className={styles.sectionTitle}>Recent Activity</h2>
        {loading ? (
          <div className={styles.loadingText}>Loading...</div>
        ) : recentActivity.length === 0 ? (
          <div className={styles.emptyText}>No activity yet. Create a contract to get started.</div>
        ) : (
          <div className={styles.activityList}>
            {recentActivity.map((item, i) => (
              <div key={i} className={styles.activityItem}>
                <div className={styles.activityType}>{item.type}</div>
                <div className={styles.activityLabel}>{item.label}</div>
                <StatusBadge status={item.status} colorOverrides={item.type === 'Movement' ? MOVEMENT_COLORS : item.type === 'Accounting' ? ACCOUNTING_COLORS : undefined} />
                <div className={styles.activityDate}>
                  {new Date(item.date).toLocaleDateString()}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
