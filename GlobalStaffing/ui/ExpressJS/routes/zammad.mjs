import { Router } from 'express';
import zammadController from '../controllers/zammad.mjs';

const router = Router();

router.post('/', zammadController.zammadGetTickets);

export default router;
