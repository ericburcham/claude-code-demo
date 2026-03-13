import axios from 'axios';
import type { BalancePeriodDto } from '../types';

const api = axios.create({ baseURL: '/api/accounting' });

export const accountingApi = {
  getBalancePeriods: async (): Promise<BalancePeriodDto[]> => {
    const { data } = await api.get<BalancePeriodDto[]>('/balance-periods');
    return data;
  },

  getBalancePeriod: async (id: string): Promise<BalancePeriodDto> => {
    const { data } = await api.get<BalancePeriodDto>(`/balance-periods/${id}`);
    return data;
  },
};
