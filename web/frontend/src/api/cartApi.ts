import api from "./axiosConfig.ts";
import type { CartItem, Order } from "../interfaces/cart.ts";
import type {Product} from "../interfaces/product.ts";

export const getMyCart = async (signal?: AbortSignal) =>
    (await api.get<CartItem[]>("/cart/me", { signal })).data;

export async function getCartById(cartId: string, signal?: AbortSignal) {
   const res =  await api.get<CartItem[]>(`/cart/${cartId}`, { signal });
   return res.data;
}

export const getCartRecommendations = async (signal?: AbortSignal) =>
    (await api.get<Product[]>("/cart/me/recommendations", { signal })).data;

export const addToCart = async (productId: string, quantity = 1) =>
    (await api.post<CartItem>("/cart", {productId, quantity})).data

export const updateCartItem = async (cartItemId: string, productId: string, quantity: number) =>
    api.put(`/cart/${cartItemId}`, { productId, quantity });

export const removeCartItem = async (cartId: string) => api.delete(`/cart/${cartId}`);

export const checkout = async () => (await api.post<Order>("/order")).data;