import { Router } from 'express';
import auth from '../middleware/auth.mjs';
import googlePlacesRoutes from './google-places.mjs';

const router = Router();

router.get('/', (req, res) => {
	res.send('BBA Middleware ExpressJS Running');
});

router.use('/google-places', auth, googlePlacesRoutes);

export default router;
