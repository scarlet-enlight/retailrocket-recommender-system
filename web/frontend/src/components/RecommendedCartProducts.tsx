import { useEffect, useState } from "react";
import axios from "axios";
import ProductCard from "./ProductCard.tsx";
import type { Product } from "../interfaces/product.ts";
import {getCartRecommendations} from "../api/cartApi.ts";

const RecommendedCartProducts = ({ productIds }: { productIds: string[] }) => {
    const [products, setProducts] = useState<Product[]>([]);
    const [loading, setLoading] = useState(false);
    const key = [...productIds].sort().join(",");

    useEffect(() => {
        if (!key) {
            setProducts([]);
            setLoading(false);
            return;
        }

        const controller = new AbortController();
        setLoading(true);

        getCartRecommendations(controller.signal)
            .then(setProducts)
            .catch((err) => {
                if (!axios.isCancel(err)) setProducts([]);
            })
            .finally(() => {
                if (!controller.signal.aborted) setLoading(false);
            });

        return () => controller.abort();
    }, [key]);

    if (!loading && products.length === 0) return null;

    return (
        <section className="mt-5">
            <h2 className="h4 mb-3">Customers also bought</h2>
            {loading && <div className="text-secondary">Loading recommendations...</div>}
            <div className="row row-cols-2 row-cols-md-3 row-cols-lg-5 g-3">
                {products.map((p) => (
                    <div className="col" key={p.productId}>
                        <ProductCard product={p} />
                    </div>
                ))}
            </div>
        </section>
    );
};

export default RecommendedCartProducts;