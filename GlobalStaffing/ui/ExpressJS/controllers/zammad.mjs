import axios from 'axios';
import config from '../config/index.mjs';

const controller = {

	zammadGetTickets: async (req, res) => {
        try {
			const response = await axios.get(`${config.ZAMMAD_API_URL}/tickets`, {
				headers: {
					'origin': 'x-requested-with',
					'Authorization': `Bearer ${config.ZAMMAD_API_KEY}`,
					'X-On-Behalf-of': req.body.email,
                    'Accept': 'application/json',
                    'Content-Type': 'application/json',
				},
                validateStatus: () => true
			})
            // res.send({'code': response.status, 'data': response.data });
            if (response.status == 200){
                res.send({'code': response.status, 'data': response.data });
            }else{
                res.status(response.status).send({'code': response.status, 'data': response.data });
            }
            
			
		} catch (err) {
			// res.status(500).send(err.message);
            
			res.status(500).send({'code':err.status,  'message': err.message});
		}
	},

    zammadGetTicketsGroups: async (req, res) => {
   
        try {
			const response = await axios.get(`${config.ZAMMAD_API_URL}/groups`, {
				headers: {
					'origin': 'x-requested-with',
					'Authorization': `Bearer ${config.ZAMMAD_API_KEY}`,	
                    'Accept': 'application/json',
                    'Content-Type': 'application/json',				
				},
                validateStatus: () => true
			})
            if (response.status == 200){
                res.send({'code': response.status, 'data': response.data });
            }else{
                res.status(response.status).send({'code': response.status, 'data': response.data });
            }
            
			
		} catch (err) {
			// res.status(500).send(err.message);
            
			res.status(500).send({'code':err.status,  'message': err.message});
		}
	},


    zammadSubmitTickets: async (req, res) => {
        // res.status(500).send({'code': req.body});
        try {
			const response = await axios.post(`${config.ZAMMAD_API_URL}/tickets`, req.body, {
                
				headers: {
					'origin': 'x-requested-with',
					'Authorization': `Bearer ${config.ZAMMAD_API_KEY}`,	
                    // 'Accept': 'application/json',
                    // 'Content-Type': 'application/json',				
				},
                validateStatus: () => true
			})
            if (response.status == 201){
                res.send({'code': response.status, 'data': response.data });
            }else{
                res.status(response.status).send({'code': response.status, 'data': response.data });
            }
            
			
		} catch (err) {
			// res.status(500).send(err.message);
            
			res.status(500).send({'code':err.status,  'message': err.message});
		}
    },
    zammadCreateArticles: async (req, res) => {
        // res.status(500).send({'code': req.body});
        try {
			const response = await axios.post(`${config.ZAMMAD_API_URL}/ticket_articles`, req.body, {
                
				headers: {
					'origin': 'x-requested-with',
					'Authorization': `Bearer ${config.ZAMMAD_API_KEY}`,	
                    // 'Accept': 'application/json',
                    // 'Content-Type': 'application/json',				
				},
                validateStatus: () => true
			})
            if (response.status == 200){
                res.send({'code': response.status, 'data': response.data });
            }else{
                res.status(response.status).send({'code': response.status, 'data': response.data });
            }
            
			
		} catch (err) {
			// res.status(500).send(err.message);
            
			res.status(500).send({'code':err.status,  'message': err.message});
		}
    },
    

    
    zammadUpdateTickets: async (req, res) => {
        try {
			const response = await axios.put(`${config.ZAMMAD_API_URL}/tickets/`+req.body.ticketID, req.body.body, {
                
				headers: {
					'origin': 'x-requested-with',
					'Authorization': `Bearer ${config.ZAMMAD_API_KEY}`,	
                    // 'Accept': 'application/json',
                    // 'Content-Type': 'application/json',				
				},
                validateStatus: () => true
			})
            if (response.status == 200){
                res.send({'code': response.status, 'data': response.data });
            }else{
                res.status(response.status).send({'code': response.status, 'data': response.data });
            }
            
			
		} catch (err) {
			// res.status(500).send(err.message);
            
			res.status(500).send({'code':err.status,  'message': err.message});
		}
    },

    zammadGetArticles: async (req, res) => {
        try {
			const response = await axios.get(`${config.ZAMMAD_API_URL}/ticket_articles/by_ticket/`+req.body.ticketID, {
                
				headers: {
					'origin': 'x-requested-with',
					'Authorization': `Bearer ${config.ZAMMAD_API_KEY}`,	
                    // 'Accept': 'application/json',
                    // 'Content-Type': 'application/json',				
				},
                validateStatus: () => true
			})
            if (response.status == 200){
                if(response.data.length == 1){
                    res.send({'code': response.status, 'data': [] });
                }else{
                    res.send({'code': response.status, 'data': response.data });
                }
               
            }else{
                res.status(response.status).send({'code': response.status, 'data': response.data });
            }
            
			
		} catch (err) {
			// res.status(500).send(err.message);
            
			res.status(500).send({'code':err.status,  'message': err.message});
		}
    },
};

export default controller;
