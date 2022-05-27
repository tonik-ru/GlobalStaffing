import axios from 'axios';
import config from '../config/index.mjs';

const controller = {
	zammadGetTickets: async (req, res) => {
        try {
			let url = config.ZAMMAD_API_URL+'/tickets'
            let apikey = config.ZAMMAD_API_KEY;
            console.log('apikey');
            const response = await axios.get(url, {
                headers: {
                    origin: 'x-requested-with',
                    Authorization: 'Bearer '+apikey,
                    'X-On-Behalf-of': req.email
                }
            });
			res.send(response.data);
		} catch (err) {
			res.status(500).send(err.message);
		}
	},
};

export default controller;
