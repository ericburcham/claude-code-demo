import type { ContractStatus, NominationStatus } from '../types';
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
};

interface Props {
  status: ContractStatus | NominationStatus;
}

export default function StatusBadge({ status }: Props) {
  const color = statusColors[status] || 'gray';
  return (
    <span className={`${styles.badge} ${styles[color]}`}>
      {status.replace('InProgress', 'In Progress')}
    </span>
  );
}
