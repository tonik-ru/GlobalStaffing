import bbaFetch from '../helpers/fetch.mjs';
import config from '../config/index.mjs';

const controller = {
	zammadGetTickets: async (req, res) => {
		const response = await bbaFetch(`${config.ZAMMAD_API_URL}/tickets`, {
			headers: {
				origin: 'x-requested-with',
				Authorization: `Bearer ${config.ZAMMAD_API_KEY}`,
				'X-On-Behalf-of': req.body.email,
				Accept: 'application/json',
				'Content-Type': 'application/json',
			},
		});
		res.status(response.status).send({ code: response.status, data: response.data, error: response.error });
	},
};

export default controller;
