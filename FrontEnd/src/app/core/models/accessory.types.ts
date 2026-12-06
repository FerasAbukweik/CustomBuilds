export interface Accessory {
  id: string;
  name: string;
  price: number;
  category: string;
  image: string;
  detailImage?: string;
  description?: string;
  contents?: string;
}
