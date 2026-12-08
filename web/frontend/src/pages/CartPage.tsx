import {useEffect, useState} from "react";
import {Link} from "react-router-dom";
import axios from "axios";
import {getMyCart, updateCartItem, removeCartItem, checkout} from "../api/cartApi.ts";
import {getErrorMessage} from "../api/getErrorMessage.ts";
import type {CartItem, Order} from "../interfaces/cart.ts";
import RecommendedCartProducts from "../components/RecommendedCartProducts.tsx";

const CartPage = () => {
    const [items, setItems] = useState<CartItem[]>([]);
    const [loading, setLoading] = useState(true);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string | null>(null);
    const [order, setOrder] = useState<Order | null>(null);

    useEffect(() => {
        const controller = new AbortController();

        getMyCart(controller.signal)
            .then(setItems)
            .catch((err) => {
                if (axios.isCancel(err)) return;
                setError(getErrorMessage(err));
            })
            .finally(() => {
                if (!controller.signal.aborted) setLoading(false);
            });
        return () => controller.abort();
    }, []);

    const total = items.reduce((sum, i) => sum + i.product.price * i.quantity, 0);

    const run = async (action: () => Promise<void>) => {
        setBusy(true);
        setError(null);
        try {
            await action();
        } catch (err) {
            setError(getErrorMessage(err));
        } finally {
            setBusy(false);
        }
    };

    const changeQuantity = (item: CartItem, quantity: number) => {
        if (quantity < 1) return;
        return run(async () => {
            await updateCartItem(item.cartId, item.product.productId, quantity);
            setItems((prev) => prev.map((i) => (i.cartId === item.cartId ? {...i, quantity} : i)));
        });
    };

    const remove = (item: CartItem) =>
        run(async () => {
            await removeCartItem(item.cartId);
            setItems((prev) => prev.filter((i) => i.cartId !== item.cartId));
        });

    const buy = () =>
        run(async () => {
            const created = await checkout();
            setOrder(created);
            setItems([]);
        });

    if (order) {
        return (
            <div className="alert alert-success" role="alert">
                <h1 className="h4">Thank you for your order!</h1>
                <p className="mb-2">Order total: {order.total.toFixed(2)} PLN</p>
                <Link to="/">Continue shopping</Link>
            </div>
        );
    }

    return (
        <div>
            <h1 className="h2 mb-4">Your cart</h1>
            {loading && <div className="text-secondary">Loading cart...</div>}
            {error && <div className="alert alert-danger" role="alert">{error}</div>}
            {!loading && items.length === 0 && (
                <p className="text-secondary">Your cart is empty. <Link to="/">Browse products</Link></p>
            )}

            {items.length > 0 && (
                <>
                    <ul className="list-group mb-3">
                        {items.map((item) => (
                            <li key={item.cartId} className="list-group-item d-flex align-items-center gap-3">
                                <Link className="me-auto" to={`/product/${item.product.productId}`}>
                                    {item.product.name}
                                </Link>
                                <span>{item.product.price.toFixed(2)} PLN</span>
                                <div className="btn-group btn-group-sm">
                                    <button className="btn btn-outline-secondary" disabled={busy || item.quantity <= 1}
                                            onClick={() => changeQuantity(item, item.quantity - 1)}>-
                                    </button>
                                    <span className="btn btn-outline-secondary disabled">{item.quantity}</span>
                                    <button className="btn btn-outline-secondary" disabled={busy}
                                            onClick={() => changeQuantity(item, item.quantity + 1)}>+
                                    </button>
                                </div>
                                <strong>{(item.product.price * item.quantity).toFixed(2)} PLN</strong>
                                <button className="btn btn-sm btn-outline-danger" disabled={busy}
                                        onClick={() => remove(item)}>Remove
                                </button>
                            </li>
                        ))}
                    </ul>
                    <div className="d-flex justify-content-between align-items-center">
                        <span className="h5 mb-0">Total: {total.toFixed(2)} PLN</span>
                        <button className="btn btn-primary" disabled={busy} onClick={buy}>Buy now</button>
                    </div>
                    {items.length > 0 && (
                        <RecommendedCartProducts productIds={items.map((i) => i.product.productId)} />
                    )}
                </>
            )}
        </div>
    );
};

export default CartPage;