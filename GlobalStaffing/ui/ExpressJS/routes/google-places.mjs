import { Router } from 'express';
import googlePlacesController from '../controllers/google-places.mjs';

const router = Router();

router.get('/', googlePlacesController.getPlaces);

export default router;
