import { useEffect, useState } from "react";
import axios from "axios";
import { getRecommendations } from "../api/productsApi.ts";
import { getErrorMessage } from "../api/getErrorMessage.ts";
import ProductCard from "./ProductCard.tsx";
import type { Product } from "../interfaces/product.ts";

const RecommendedProducts = ({ productId }: { productId: string }) => {
    const [products, setProducts] = useState<Product[]>([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        const controller = new AbortController();
        setLoading(true);
        setError(null);
        setProducts([]);

        getRecommendations(productId, controller.signal)
            .then(setProducts)
            .catch((err) => {
                if (axios.isCancel(err)) return;
                setError(getErrorMessage(err));
            })
            .finally(() => {
                if (!controller.signal.aborted) setLoading(false);
            });
        return () => controller.abort();
    }, [productId]);

    if (!loading && !error && products.length === 0) return null;

    return (
        <section className="mt-5">
            <h2 className="h4 mb-3">Customers also bought</h2>
            {loading && <div className="text-secondary">Loading recommendations...</div>}
            {error && <div className="alert alert-danger" role="alert">{error}</div>}
            <div className="row row-cols-2 row-cols-md-3 row-cols-lg-5 g-3 p-2">
                {products.map((p) => (
                    <div className="col" key={p.productId}>
                        <ProductCard product={p} />
                    </div>
                ))}
            </div>
        </section>
    );
};

export default RecommendedProducts;