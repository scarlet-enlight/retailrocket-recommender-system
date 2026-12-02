import api from "../api/axiosConfig.ts"

export async function resetForgottenPassword(token: string, newPassword: string, repeatPassword: string): Promise<string> {
    const res = await api.post<{ message: string }>("/user/reset-password/confirm", {token, newPassword, repeatPassword})
    return res.data.message;
}