import type { ContractStatus, NominationStatus, MovementStatus, BalancePeriodStatus } from '../types';
import styles from './StatusBadge.module.css';

const statusColors: Record<string, string> = {
  Draft: 'gray',
  Active: 'green',
  Suspended: 'amber',
  Expired: 'red',
  Submitted: 'blue',
  Scheduled: 'purple',
  InProgress: 'orange',
  Completed: 'green',
  Rejected: 'red',
  InTransit: 'purple',
  Delivered: 'orange',
  Confirmed: 'green',
};

interface Props {
  status: ContractStatus | NominationStatus | MovementStatus | BalancePeriodStatus;
  colorOverrides?: Record<string, string>;
}

export default function StatusBadge({ status, colorOverrides }: Props) {
  const color = (colorOverrides ? { ...statusColors, ...colorOverrides } : statusColors)[status] || 'gray';
  return (
    <span className={`${styles.badge} ${styles[color]}`}>
      {status.replace('InProgress', 'In Progress').replace('InTransit', 'In Transit')}
    </span>
  );
}
