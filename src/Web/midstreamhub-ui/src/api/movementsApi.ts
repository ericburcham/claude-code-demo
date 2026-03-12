import axios from 'axios';
import type { MovementDto, ConfirmMovementCommand } from '../types';

const api = axios.create({ baseURL: '/api/movements' });

export const movementsApi = {
  getMovements: async (status?: string, nominationId?: string): Promise<MovementDto[]> => {
    const params: Record<string, string> = {};
    if (status) params.status = status;
    if (nominationId) params.nominationId = nominationId;
    const { data } = await api.get<MovementDto[]>('', { params });
    return data;
  },

  getMovement: async (id: string): Promise<MovementDto> => {
    const { data } = await api.get<MovementDto>(`/${id}`);
    return data;
  },

  confirmMovement: async (id: string, command: ConfirmMovementCommand): Promise<void> => {
    await api.put(`/${id}/confirm`, command);
  },

  beginTransit: async (id: string): Promise<void> => {
    await api.put(`/${id}/begin-transit`);
  },

  deliverMovement: async (id: string): Promise<void> => {
    await api.put(`/${id}/deliver`);
  },
};
