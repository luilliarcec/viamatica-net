export interface ServiceDto {
  id: number;
  name: string;
  description: string;
  speedMbps: number;
  price: number;
  devices: string[];
}

export interface PaymentMethodDto {
  id: number;
  description: string;
}
