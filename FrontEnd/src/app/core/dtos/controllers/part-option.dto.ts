export interface PartOptionDTO {
  id: string;
  name: string;
  price: number;
  stock: number;
  visible: boolean;
  color: string;
  thumbnail: string;
  frontImage?: string | null;
  rearImage?: string | null;
  position: number;
}
