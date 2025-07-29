type objectFindConditions = 'empty' | 'notEmpty';
export const deepSearch = (obj: any, searchTerm: string, config: { caseSensitive?: boolean; objectFind?: Record<string, objectFindConditions> } = {}): boolean => {
	if (!searchTerm) return true;
	if (obj === null || obj === undefined) return false;

	searchTerm = searchTerm.toLowerCase();

	if (config.objectFind && typeof obj === 'object') {
		for (const key in config.objectFind) {
			if (config.objectFind[key] === 'notEmpty' && obj[key]) {
				return true;
			}
		}
	}

	if (typeof obj === 'string' || typeof obj === 'number') {
		return String(obj).toLowerCase().includes(searchTerm);
	}

	if (Array.isArray(obj)) {
		if (config.objectFind) {
			return obj.some((item) => deepSearch(item, searchTerm, config));
		} else {
			return obj.some((item) => deepSearch(item, searchTerm));
		}
	}

	if (typeof obj === 'object' && obj !== null) {
		if (config.objectFind) {
			return Object.values(obj).some((item) => deepSearch(item, searchTerm, config));
		} else {
			return Object.values(obj).some((item) => deepSearch(item, searchTerm));
		}
	}

	return false;
};
