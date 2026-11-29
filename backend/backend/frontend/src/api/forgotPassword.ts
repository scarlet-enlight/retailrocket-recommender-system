import api from "../api/axiosConfig.ts"

export async function requestPasswordReset(email: string): Promise<string> {
    const res = await api.post<{ message: string }>("/user/forgot-password", { email });
    return res.data.message;
};