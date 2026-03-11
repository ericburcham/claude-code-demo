import axios from 'axios';
import type { ContractDto, CounterpartyDto, ProductDto, CreateContractCommand } from '../types';

const api = axios.create({ baseURL: '/api/contracts' });

export const contractsApi = {
  getContracts: async (status?: string): Promise<ContractDto[]> => {
    const params = status ? { status } : {};
    const { data } = await api.get<ContractDto[]>('', { params });
    return data;
  },

  getContract: async (id: string): Promise<ContractDto> => {
    const { data } = await api.get<ContractDto>(`/${id}`);
    return data;
  },

  createContract: async (command: CreateContractCommand): Promise<{ id: string }> => {
    const { data } = await api.post<{ id: string }>('', command);
    return data;
  },

  activateContract: async (id: string): Promise<void> => {
    await api.put(`/${id}/activate`);
  },

  suspendContract: async (id: string): Promise<void> => {
    await api.put(`/${id}/suspend`);
  },

  getProducts: async (): Promise<ProductDto[]> => {
    const { data } = await api.get<ProductDto[]>('/products');
    return data;
  },

  getCounterparties: async (): Promise<CounterpartyDto[]> => {
    const { data } = await api.get<CounterpartyDto[]>('/counterparties');
    return data;
  },
};
