// Types matching backend DTOs

export interface ContractDto {
  id: string;
  contractNumber: string;
  counterpartyId: string;
  counterpartyName: string;
  productCode: string;
  productName: string;
  contractType: string;
  effectiveDate: string;
  expirationDate: string;
  maxVolumeAmount: number;
  maxVolumeUnitOfMeasure: string;
  status: ContractStatus;
}

export type ContractStatus = 'Draft' | 'Active' | 'Suspended' | 'Expired';

export interface CounterpartyDto {
  id: string;
  name: string;
  shortCode: string;
  isActive: boolean;
}

export interface ProductDto {
  id: string;
  code: string;
  name: string;
  defaultUnitOfMeasure: string;
  apiGravity: number;
}

export interface CreateContractCommand {
  contractNumber: string;
  counterpartyId: string;
  productCode: string;
  contractType: string;
  effectiveDate: string;
  expirationDate: string;
  maxVolume: number;
  unitOfMeasure: string;
}

export interface NominationDto {
  id: string;
  nominationNumber: string;
  contractId: string;
  contractNumber: string;
  productCode: string;
  productName: string;
  nominatedVolumeAmount: number;
  nominatedVolumeUnitOfMeasure: string;
  nominationDate: string;
  scheduledDeliveryDate: string;
  status: NominationStatus;
  rejectionReason: string | null;
}

export type NominationStatus = 'Submitted' | 'Scheduled' | 'InProgress' | 'Completed' | 'Rejected';

export interface CreateNominationCommand {
  contractId: string;
  productCode: string;
  nominatedVolume: number;
  unitOfMeasure: string;
  scheduledDeliveryDate: string;
}

export interface ContractInfoDto {
  id: string;
  contractNumber: string;
  productCode: string;
  productName: string;
  status: string;
  maxVolumeAmount: number;
  maxVolumeUnitOfMeasure: string;
}

export interface MovementDto {
  id: string;
  movementNumber: string;
  nominationId: string;
  contractId: string;
  contractNumber: string;
  productCode: string;
  productName: string;
  scheduledVolumeAmount: number;
  scheduledVolumeUnitOfMeasure: string;
  actualVolumeAmount: number | null;
  actualVolumeUnitOfMeasure: string | null;
  scheduledDate: string;
  confirmedDate: string | null;
  measurementGravity: number | null;
  measurementTemperature: number | null;
  receiptPoint: string;
  deliveryPoint: string;
  status: MovementStatus;
  rejectionReason: string | null;
}

export type MovementStatus = 'Scheduled' | 'InTransit' | 'Delivered' | 'Confirmed' | 'Rejected';

export interface ConfirmMovementCommand {
  actualVolume: number;
  measurementGravity: number | null;
  measurementTemperature: number | null;
}

// Accounting
export interface BalancePeriodDto {
  id: string;
  nominationId: string;
  nominationNumber: string;
  movementId: string;
  periodStart: string;
  periodEnd: string;
  plannedVolumeAmount: number;
  actualVolumeAmount: number;
  unitOfMeasure: string;
  variance: number;
  variancePercent: number;
  status: BalancePeriodStatus;
  adjustmentVolumeAmount: number | null;
  adjustmentReason: string | null;
}

export type BalancePeriodStatus = 'Pending' | 'Reconciled' | 'AdjustmentRequired' | 'Adjusted';
