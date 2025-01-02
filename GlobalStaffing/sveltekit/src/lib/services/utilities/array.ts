export const deepSearch = (obj: any, searchTerm: string): boolean => {
    if (!searchTerm) return true;
    searchTerm = searchTerm.toLowerCase();
debugger
    if (typeof obj === 'string' || typeof obj === 'number') {
        return String(obj).toLowerCase().includes(searchTerm);
    }

    if (Array.isArray(obj)) {
        return obj.some((item) => deepSearch(item, searchTerm));
    }

    if (typeof obj === 'object' && obj !== null) {
        return Object.values(obj).some((value) => deepSearch(value, searchTerm));
    }

    return false;
};