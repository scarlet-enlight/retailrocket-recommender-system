export interface CartItem {
    cartId: string;
    quantity: number;
    product: { productId: string; name: string; price: number };
}

export interface Order {
    orderId: string;
    total: number;
    createdAt: string;
    items: { product: { productId: string; name: string }; quantity: number; price: number }[];
}