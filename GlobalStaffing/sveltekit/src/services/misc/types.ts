export const findById = (id: any, array: any) => {
	return array.find((e: any) => {
		return e.id == id;
	})['name'];
};