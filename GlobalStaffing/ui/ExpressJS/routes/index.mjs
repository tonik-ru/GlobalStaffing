import { Router } from 'express';
import auth from '../middleware/auth.mjs';
import googlePlacesRoutes from './google-places.mjs';
import zammadRoutes from './zammad.mjs';

const router = Router();

router.get('/', (req, res) => {
	res.send('BBA Middleware ExpressJS Running');
});

router.use('/google-places', auth, googlePlacesRoutes);
router.use('/zammadGetTickets', auth, zammadRoutes);
// router.use('/zammadGetTicketsGroups', auth, zammadRoutes);

export default router;
