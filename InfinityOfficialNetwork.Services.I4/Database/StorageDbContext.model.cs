using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace InfinityOfficialNetwork.Services.IFS.StorageSubsystem.Database;
#pragma warning disable CS9113 // Parameter is unread.

partial class StorageDbContext
{
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		string provider = Database.ProviderName ?? throw new InvalidOperationException("Provider not found");

		modelBuilder.ApplyConfiguration(new VersionRecordConfiguration(provider))
			  .ApplyConfiguration(new FileRecordConfiguration(provider))
			  .ApplyConfiguration(new FileDirectoryMapRecordConfiguration(provider))
			  .ApplyConfiguration(new StreamRecordConfiguration(provider))
			  .ApplyConfiguration(new FileStreamMapRecordConfiguration(provider))
			  .ApplyConfiguration(new SegmentRecordConfiguration(provider))
			  .ApplyConfiguration(new StreamSegmentMapRecordConfiguration(provider))
			  .ApplyConfiguration(new BlobRecordConfiguration(provider))
			  .ApplyConfiguration(new MetadataRecordConfiguration(provider))
			  .ApplyConfiguration(new FileMetadataMapRecordConfiguration(provider));
	}

	protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
	{
		// Apply the converter to all DateTimeOffset properties globally
		configurationBuilder
			.Properties<DateTimeOffset>()
			.HaveConversion<DateTimeOffsetToFileTimeConverter>();

		// If you also use nullable DateTimeOffset (DateTimeOffset?), register it as well:
		configurationBuilder
			.Properties<DateTimeOffset?>()
			.HaveConversion<DateTimeOffsetToFileTimeConverter>();
	}

	internal const string SqlServerProviderString = "Microsoft.EntityFrameworkCore.SqlServer";
	internal const string SqliteProviderString = "Microsoft.EntityFrameworkCore.Sqlite";
	internal const string PostgreSqlProviderString = "Npgsql.EntityFrameworkCore.PostgreSQL";
}

public class DateTimeOffsetToFileTimeConverter : ValueConverter<DateTimeOffset, long>
{
	public DateTimeOffsetToFileTimeConverter()
		: base(
			// To provider (Database): Convert DateTimeOffset to long
			dateTimeOffset => dateTimeOffset.ToFileTime(),
			// From provider (Application): Convert long back to DateTimeOffset
			fileTime => DateTimeOffset.FromFileTime(fileTime))
	{
	}
}

public class VersionRecordConfiguration(string providerName) : IEntityTypeConfiguration<VersionRecord>
{
	public void Configure(EntityTypeBuilder<VersionRecord> builder)
	{
		builder.HasKey(v => v.Id);

		builder.Property(v => v.Id)
		 .ValueGeneratedNever();

		builder.Property(v => v.Timestamp)
		 .IsRequired();

		builder.HasIndex(v => v.Timestamp)
		 .IsUnique();

		// Sentinel value for the "Infinity" version
		builder.HasData(
			new() { Id = 1, Timestamp = DateTimeOffset.UtcNow },
			new() { Id = long.MaxValue, Timestamp = DateTimeOffset.MaxValue });

	}
}

public class FileRecordConfiguration(string providerName) : IEntityTypeConfiguration<FileRecord>
{
	public void Configure(EntityTypeBuilder<FileRecord> builder)
	{
		builder.HasKey(f => new { f.Id, f.FirstVersionId });

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(f => f.FirstVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(f => f.LastVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		var activeIndex = builder.HasIndex(f => f.Id)
						   .HasDatabaseName("IX_FileRecord_Active");

		string filter = string.Format(providerName switch
		{
			StorageDbContext.SqlServerProviderString => "[{0}] = {1}",
			StorageDbContext.SqliteProviderString => "\"{0}\" = {1}",
			StorageDbContext.PostgreSqlProviderString => "\"{0}\" = {1}",
			_ => ""
		}, nameof(FileRecord.LastVersionId), long.MaxValue);

		if (filter is not null and not "")
			activeIndex.HasFilter(filter);

		builder.HasData(new FileRecord { FirstVersionId = 1, Id = 1, IsDirectory = true });
	}
}

public class FileDirectoryMapRecordConfiguration(string providerName) : IEntityTypeConfiguration<FileDirectoryMapRecord>
{
	public void Configure(EntityTypeBuilder<FileDirectoryMapRecord> builder)
	{
		builder.HasKey(m => new { m.FileId, m.FirstVersionId });

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(m => m.FirstVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(m => m.LastVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.Property(m => m.FileName)
		 .HasMaxLength(512)
		 .IsRequired();

		builder.HasIndex(m => new { m.ParentId, m.FirstVersionId, m.LastVersionId });

		var activeIndex = builder.HasIndex(m => m.FileId)
						   .HasDatabaseName("IX_FileDirectoryMap_Active");

		string filter = string.Format(providerName switch
		{
			StorageDbContext.SqlServerProviderString => "[{0}] = {1}",
			StorageDbContext.SqliteProviderString => "\"{0}\" = {1}",
			StorageDbContext.PostgreSqlProviderString => "\"{0}\" = {1}",
			_ => ""
		}, nameof(FileDirectoryMapRecord.LastVersionId), long.MaxValue);

		if (filter is not null and not "")
			activeIndex.HasFilter(filter);
	}
}

public class StreamRecordConfiguration(string providerName) : IEntityTypeConfiguration<StreamRecord>
{
	public void Configure(EntityTypeBuilder<StreamRecord> builder)
	{
		builder.HasKey(s => new { s.Id, s.FirstVersionId });

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(s => s.FirstVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(s => s.LastVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.Property(s => s.StreamName)
		 .IsRequired()
		 .HasMaxLength(512);

		builder.HasIndex(s => new { s.FirstVersionId, s.LastVersionId });
	}
}

public class FileStreamMapRecordConfiguration(string providerName) : IEntityTypeConfiguration<FileStreamMapRecord>
{
	public void Configure(EntityTypeBuilder<FileStreamMapRecord> builder)
	{
		builder.HasKey(m => new { m.FileId, m.StreamId, m.FirstVersionId });

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(m => m.FirstVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(m => m.LastVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		var activeIndex = builder.HasIndex(m => m.FileId)
						   .HasDatabaseName("IX_FileStreamMap_Active");

		string filter = string.Format(providerName switch
		{
			StorageDbContext.SqlServerProviderString => "[{0}] = {1}",
			StorageDbContext.SqliteProviderString => "\"{0}\" = {1}",
			StorageDbContext.PostgreSqlProviderString => "\"{0}\" = {1}",
			_ => ""
		}, nameof(FileStreamMapRecord.LastVersionId), long.MaxValue);

		if (filter is not null and not "")
			activeIndex.HasFilter(filter);
	}
}

public class SegmentRecordConfiguration(string providerName) : IEntityTypeConfiguration<SegmentRecord>
{
	public void Configure(EntityTypeBuilder<SegmentRecord> builder)
	{
		builder.HasKey(b => new { b.Id, b.PageNumber, b.FirstVersionId });

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(b => b.FirstVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(b => b.LastVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<BlobRecord>()
		 .WithMany()
		 .HasForeignKey(b => b.BlobId)
		 .OnDelete(DeleteBehavior.Restrict);

		var activeIndex = builder.HasIndex(b => new { b.Id, b.PageNumber })
						   .HasDatabaseName("IX_SegmentRecord_CurrentFull");

		string filter = string.Format(providerName switch
		{
			StorageDbContext.SqlServerProviderString => "[{0}] = {1}",
			StorageDbContext.SqliteProviderString => "\"{0}\" = {1}",
			StorageDbContext.PostgreSqlProviderString => "\"{0}\" = {1}",
			_ => ""
		}, nameof(SegmentRecord.LastVersionId), long.MaxValue);

		if (filter is not null and not "")
			activeIndex.HasFilter(filter);

		string ckSql = string.Format(providerName switch
		{
			StorageDbContext.SqlServerProviderString => "[{0}] >= [{1}]",
			StorageDbContext.SqliteProviderString => "\"{0}\" >= \"{1}\"",
			StorageDbContext.PostgreSqlProviderString => "\"{0}\" >= \"{1}\"",
			_ => ""
		}, nameof(SegmentRecord.LastVersionId), nameof(SegmentRecord.FirstVersionId));

		if (ckSql is not null and not "")
			builder.ToTable(t => t.HasCheckConstraint("CK_SegmentRecord_VersionSequence", ckSql));
	}
}

public class StreamSegmentMapRecordConfiguration(string providerName) : IEntityTypeConfiguration<StreamSegmentMapRecord>
{
	public void Configure(EntityTypeBuilder<StreamSegmentMapRecord> builder)
	{
		builder.HasKey(m => new { m.StreamId, m.SegmentPageNumber, m.FirstVersionId });

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(m => m.FirstVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<VersionRecord>()
		 .WithMany()
		 .HasForeignKey(m => m.LastVersionId)
		 .OnDelete(DeleteBehavior.Restrict);

		builder.HasIndex(m => new { m.StreamId, m.SegmentPageNumber, m.FirstVersionId, m.LastVersionId })
			.HasDatabaseName("IX_StreamSegment_Lookup");
	}
}

public class BlobRecordConfiguration(string providerName) : IEntityTypeConfiguration<BlobRecord>
{
	public void Configure(EntityTypeBuilder<BlobRecord> builder)
	{
		builder.HasKey(b => b.Id);

		builder.Property(b => b.Id)
		 .ValueGeneratedNever();

		builder.Property(b => b.Sha1Hash)
		 .HasMaxLength(20)
		 .IsRequired();

		builder.HasIndex(b => b.Sha1Hash)
		 .IsUnique(true);

		// Actual payload - typically 64KB as per Segment requirements
		builder.Property(b => b.Data)
		 .IsRequired();
	}
}

public class MetadataRecordConfiguration(string providerName) : IEntityTypeConfiguration<MetadataRecord>
{
	public void Configure(EntityTypeBuilder<MetadataRecord> builder)
	{
		builder.HasKey(m => m.Id);
		builder.Property(m => m.Id).ValueGeneratedNever();

		// Seed basic metadata for the root directory ID 1 [3.1.2]
		builder.HasData(new MetadataRecord
		{
			Id = 1,
			CreationTime = DateTimeOffset.UnixEpoch,
			LastAccessTime = DateTimeOffset.UnixEpoch,
			LastWriteTime = DateTimeOffset.UnixEpoch,
			ChangeTime = DateTimeOffset.UnixEpoch,
			FileAttributes = (uint)FileAttributes.Directory
		});
	}
}

public class FileMetadataMapRecordConfiguration(string providerName) : IEntityTypeConfiguration<FileMetadataMapRecord>
{
	public void Configure(EntityTypeBuilder<FileMetadataMapRecord> builder)
	{
		builder.HasKey(m => new { m.FileId, m.MetadataId, m.FirstVersionId });

		builder.HasOne<VersionRecord>()
			.WithMany()
			.HasForeignKey(m => m.FirstVersionId)
			.OnDelete(DeleteBehavior.Restrict);

		builder.HasOne<VersionRecord>()
			.WithMany()
			.HasForeignKey(m => m.LastVersionId)
			.OnDelete(DeleteBehavior.Restrict);

		// Seed temporal link for the root directory ID 1 [3.1.2]
		builder.HasData(new FileMetadataMapRecord
		{
			FileId = 1,
			MetadataId = 1,
			FirstVersionId = 1,
			LastVersionId = long.MaxValue
		});
	}
}