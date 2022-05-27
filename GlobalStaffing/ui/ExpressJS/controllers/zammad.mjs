import axios from 'axios';
import config from '../config/index.mjs';

const controller = {
	zammadGetTickets: async (req, res) => {
		try {
			const response = await axios.get(config.ZAMMAD_API_URL);
			res.send(response.data);
		} catch (err) {
			res.status(500).send(err.message);
		}
	},
};

export default controller;
