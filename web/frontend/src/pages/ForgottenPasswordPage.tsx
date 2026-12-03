import React, {useState} from "react";
import { getErrorMessage } from "../api/getErrorMessage.ts";
import {Link} from "react-router-dom";
import {requestPasswordReset} from "../api/forgotPassword.ts";

const ForgottenPasswordPage = () => {
    const [email, setEmail] = useState("");
    const [message, setMessage] = useState("");
    const [error, setError] = useState<string | null>(null);
    const [loading, setLoading] = useState(false);

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();
        setError(null);

        if (!email.trim()) {
            setError("All fields are required.");
            return;
        }

        try{
            setLoading(true);
            setMessage(await requestPasswordReset(email.trim()));
        }
        catch{
            setError(getErrorMessage(error));
            return;
        }
        finally {
            setLoading(false);
        }
    }

    return (
        <div className="forgot-password-card">
            <h1 className="h3 mb-4">Forgot your password</h1>
            <form onSubmit={handleSubmit} className={message && "d-none"}>
                <div className="mb-3">
                    <p>Please enter the email address from your account you've forgotten your password to proceed with resetting password.</p>
                    <label htmlFor="email" className="form-label mb-3 mt-3">Email:</label>
                    <input type="email" id="email" className="form-control" name="email"
                           placeholder="Your email address" value={email} autoComplete="email" required
                           onChange={(e) => setEmail(e.target.value)}/>
                </div>
                <div className="d-grid justify-content-center align-items-center">
                    <button type="submit" className="btn btn-primary mt-3 mb-3" disabled={loading}>
                        {loading ? "Sending request..." : "Request reset link"}
                    </button>
                    <p className="mt-2 mb-1"><Link to="/login">Return to login page</Link></p>
                </div>
                {error && <div className="alert alert-danger py-2" role="alert">{error}</div>}
            </form>
            {message && <div className="alert alert-success" role="status">{message}</div>}
        </div>
    );
};

export default ForgottenPasswordPage;