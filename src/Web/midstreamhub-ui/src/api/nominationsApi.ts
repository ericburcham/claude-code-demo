import axios from 'axios';
import type { NominationDto, CreateNominationCommand, ContractInfoDto } from '../types';

const api = axios.create({ baseURL: '/api/nominations' });
const contractsApi = axios.create({ baseURL: '/api/contracts' });

export const nominationsApi = {
  getNominations: async (status?: string, contractId?: string): Promise<NominationDto[]> => {
    const params: Record<string, string> = {};
    if (status) params.status = status;
    if (contractId) params.contractId = contractId;
    const { data } = await api.get<NominationDto[]>('', { params });
    return data;
  },

  getNomination: async (id: string): Promise<NominationDto> => {
    const { data } = await api.get<NominationDto>(`/${id}`);
    return data;
  },

  createNomination: async (command: CreateNominationCommand): Promise<{ id: string }> => {
    const { data } = await api.post<{ id: string }>('', command);
    return data;
  },

  rejectNomination: async (id: string, reason: string): Promise<void> => {
    await api.put(`/${id}/reject`, { reason });
  },

  getActiveContracts: async (): Promise<ContractInfoDto[]> => {
    const { data } = await contractsApi.get<ContractInfoDto[]>('', { params: { status: 'Active' } });
    return data;
  },
};
