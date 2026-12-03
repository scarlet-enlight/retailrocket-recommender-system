import axios from "axios";

function formatWait(seconds: number): string {
    return seconds < 90 ? `${seconds} seconds` : `${Math.ceil(seconds / 60)} minutes`;
}

export function getErrorMessage(err: unknown): string {
    if (axios.isAxiosError(err)) {
        if (err.response?.status === 429){
            const seconds = Number(err.response.headers["retry-after"]);
            return Number.isFinite(seconds) && seconds > 0
                ? `Too many requests. Please try again in ${formatWait(seconds)} seconds.`
                : "Too many requests. Please try again later.";
        }
        const message = err.response?.data?.message;

        if (typeof message === "string" && message) return message;


        if (err.response?.data?.message) return err.response.data.message;
        if (!err.response) return "Cannot reach the server. Please check your connection.";
    }
    return err instanceof Error ? err.message : "Something went wrong. Please try again.";
}