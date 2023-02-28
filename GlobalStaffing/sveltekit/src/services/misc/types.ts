export const findById = (id: any, array: any) => {
	return array.find((e: any) => {
		return e.id == id;
	})['name'];
};

export const getKeyByValue = (obj: any, value: any) => Object.keys(obj).find((key) => obj[key] === value);