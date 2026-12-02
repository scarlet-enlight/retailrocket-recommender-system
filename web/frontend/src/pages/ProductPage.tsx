import { useEffect, useState } from "react";
import {Link, useNavigate, useParams} from "react-router-dom";
import type { Product } from "../interfaces/product.ts";
import { loadProduct } from "../api/loadProduct.ts";
import { getErrorMessage } from "../api/getErrorMessage.ts";
import axios from "axios";
import RecommendedProducts from "../components/RecommendedProducts.tsx";
import {addToCart, getMyCart} from "../api/cartApi.ts";

const DEFAULT_IMAGE = "/images/default-image.jpeg";

const ProductPage = () => {
    const [adding, setAdding] = useState(false);
    const [notice, setNotice] = useState<{ ok: boolean; text: string } | null>(null);
    const [inCart, setInCart] = useState(false);
    const [product, setProduct] = useState<Product>();
    const [src, setSrc] = useState(product?.imageUrl || DEFAULT_IMAGE);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    const {guid} = useParams();

    const navigate = useNavigate();

    useEffect(() => {
        if (!guid) return;
        setInCart(false);

        const controller = new AbortController();
        setLoading(true);
        setError(null);

        loadProduct(guid, controller.signal)
            .then(setProduct)
            .catch((err) => {
                if (axios.isCancel(err)) return;
                setError(getErrorMessage(err))
            })
            .finally(() => {
                if (!controller.signal.aborted) setLoading(false)
            });

        getMyCart(controller.signal)
            .then((items) =>
                setInCart(items.some((i) => i.product.productId.toLowerCase() === guid.toLowerCase())))
            .catch(() => {}); // not logged in or network error: leave the button enabled
        return () => controller.abort();

        return () => controller.abort();
    }, [guid]);

    const handleAddToCart = async () => {
        if (!product) return;
        setAdding(true);
        setNotice(null);
        try {
            await addToCart(product.productId, 1);
            setNotice({ ok: true, text: "Added to cart." });
        } catch (err) {
            if (axios.isAxiosError(err) && err.response?.status === 401) {
                navigate("/login"); // adjust to your login route
                return;
            }
            setNotice({ ok: false, text: getErrorMessage(err) });
        } finally {
            setAdding(false);
        }
    };

    return(
        <div>
            <Link className="mb-3 d-sm-inline-block" to="/">Return to products</Link>
            {loading && <div className="text-secondary">Loading product...</div>}
            {error && <div className="alert alert-danger" role="alert">{error}</div>}
            {!loading && !error && !product && (
                <p className="text-secondary">Product is not available.</p>
            )}

            {product && (
                <article className="row g-4 g-lg-5">
                    <div className="col-md-6">
                        <div className="product-photo ratio ratio-4x3 border">
                            <img
                                src={src}
                                alt={product.name}
                                onError={() => { if (src !== DEFAULT_IMAGE) setSrc(DEFAULT_IMAGE); }}
                            />
                        </div>
                    </div>
                    <div className="col-md-6">
                        {product.category?.name && (
                            <p className="text-secondary small text-uppercase mb-1">{product.category.name}</p>
                        )}
                        <h1 className="h1">{product.name}</h1>
                        <p>{product.price.toFixed(2)} PLN</p>

                        <p className={product.isAvailable ? "text-success" : "text-danger"}>
                            {/*perhaps we could pass to products how many are there in stock?*/}
                            {product.isAvailable ? `In Stock -  pcs` : "Currently unavailable"}
                        </p>
                        <button type="button" className="btn btn-primary"
                                disabled={!product.isAvailable || adding || inCart} onClick={handleAddToCart}>
                            {inCart ? "In cart" : adding ? "Adding..." : "Add to cart"}
                        </button>
                        {inCart && <Link className="ms-3" to="/cart">View cart</Link>}
                        {notice && !notice.ok && <p className="mt-2 text-danger">{notice.text}</p>}
                        {notice && (
                            <p className={`mt-2 ${notice.ok ? "text-success" : "text-danger"}`}>
                                {notice.text} {notice.ok && <Link to="/cart">Go to cart</Link>}
                            </p>
                        )}
                    </div>
                    <RecommendedProducts productId={product.productId} />
                </article>
            )}
        </div>
    )
}

export default ProductPage;