import React, {useState} from "react";
import {getErrorMessage} from "../api/getErrorMessage.ts";
import {resetForgottenPassword} from "../api/resetForgottenPassword.ts";
import PasswordInput from "../components/PasswordInput.tsx";
import {useNavigate, useSearchParams} from "react-router-dom";

const PasswordResetPage = ()=> {
    const [newPassword, setNewPassword] = useState("");
    const [repeatPassword, setRepeatPassword] = useState("");
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const navigate = useNavigate();
    const [searchParams] = useSearchParams();

    const handleResetPassword= async (e: React.FormEvent) => {
        e.preventDefault();
        setError(null);

        const token = searchParams.get("token");
        if (!token) {
            setError("This reset link is invalid or has expired.");
            return;
        }

        try{
            setLoading(true);
            await resetForgottenPassword(token, newPassword, repeatPassword);
            navigate("/login", { replace: true});
        }
        catch(err){
            setError(getErrorMessage(err));
        }
        finally {
            setLoading(false);
        }
    }

    return (
        <div className="reset-password-card">
            <h1 className="h3 mb-4">Reset your password</h1>
            <form onSubmit={handleResetPassword}>
                <div className="mb-3">
                    <PasswordInput id={"password"}
                                   label={"Password: "}
                                   value={newPassword}
                                   onChange={setNewPassword}
                                   autoComplete={"current-password"}
                                   placeholder={"Your password"}/>
                </div>
                <div className="mb-3">
                    <PasswordInput id={"password"}
                                   label={"Password: "}
                                   value={repeatPassword}
                                   onChange={setRepeatPassword}
                                   autoComplete={"current-password"}
                                   placeholder={"Your password"}/>
                </div>
                <div className="d-grid justify-content-center align-items-center">
                    <button type="submit" className="btn btn-primary mt-3 mb-3" disabled={loading}>
                        {loading ? "Resetting password..." : "Reset password"}
                    </button>
                </div>
                {error && <div className="alert alert-danger py-2" role="alert">{error}</div>}
            </form>
        </div>
    )
}

export default PasswordResetPage;