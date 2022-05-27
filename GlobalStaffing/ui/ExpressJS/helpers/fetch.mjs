import axios from 'axios';

const handleError = (error) => {
	const ret = {
		status: 500,
		error: null,
	};
	if (error.response) {
		const { status, headers, data } = error.response;
		ret.status = status;
		ret.error = headers['x-failure'] ? headers['x-failure'] : data;
	} else if (error.request) {
		ret.status = 500;
		ret.error = 'Request was made, but no response was received';
	} else {
		ret.status = 500;
		ret.error = error.message;
	}
	return ret;
};

const bbaFetch = async (url, config = {}, type = 'GET', data = null) => {
	const response = {
		status: 200,
		data: null,
		error: null,
	};
	try {
		let ret = null;
		if (type === 'GET') {
			ret = await axios.get(url, config);
		} else if (type === 'POST') {
			ret = await axios.post(url, data, config);
		}
		response.data = ret.data;
	} catch (error) {
		const ret = handleError(error);
		response.status = ret.status;
		response.error = ret.error;
	}
	return response;
};

export default bbaFetch;
