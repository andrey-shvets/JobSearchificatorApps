-- The Collector looks up jobs by their external ID. Not unique: the same job can be added more than once.
CREATE INDEX jobs_external_id ON jobs (external_id);
